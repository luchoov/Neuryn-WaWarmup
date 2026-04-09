using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WarmupPlatform.BehaviorSimulator;
using WarmupPlatform.DialogEngine;
using WarmupPlatform.EvolutionAdapter;
using WarmupPlatform.InstanceManager;
using WarmupPlatform.Shared;

namespace WarmupPlatform.FlowExecutors;

public static class DependencyInjection
{
    public static IServiceCollection AddFlowExecutors(this IServiceCollection services)
    {
        services.AddScoped<FlowAExecutor>();
        services.AddScoped<FlowBExecutor>();
        services.AddScoped<ConversationJob>();
        return services;
    }
}

public sealed class ConversationJob(
    WarmupPlatformDbContext dbContext,
    FlowAExecutor flowAExecutor,
    FlowBExecutor flowBExecutor,
    IWarmupConcurrencyManager concurrencyManager,
    ILogger<ConversationJob> logger)
{
    public async Task ExecuteFlowAAsync(Guid instanceId, CancellationToken ct = default)
    {
        var config = await dbContext.OrchestratorConfigs
            .AsNoTracking()
            .OrderByDescending(x => x.UpdatedAt)
            .FirstOrDefaultAsync(ct)
            ?? new OrchestratorConfig();

        await using var lease = await concurrencyManager.TryAcquireAsync(config.MaxConcurrentInstances, ct);
        if (lease is null)
        {
            logger.LogInformation("Skipping FlowA for instance {InstanceId} because there is no concurrency slot available.", instanceId);
            return;
        }

        await flowAExecutor.ExecuteAsync(instanceId, ct);
    }

    public async Task ExecuteFlowBAsync(Guid instanceId, CancellationToken ct = default)
    {
        var config = await dbContext.OrchestratorConfigs
            .AsNoTracking()
            .OrderByDescending(x => x.UpdatedAt)
            .FirstOrDefaultAsync(ct)
            ?? new OrchestratorConfig();

        await using var lease = await concurrencyManager.TryAcquireAsync(config.MaxConcurrentInstances, ct);
        if (lease is null)
        {
            logger.LogInformation("Skipping FlowB for instance {InstanceId} because there is no concurrency slot available.", instanceId);
            return;
        }

        await flowBExecutor.ExecuteAsync(instanceId, ct);
    }
}

public sealed class FlowAExecutor(
    WarmupPlatformDbContext dbContext,
    DialogEngine.DialogEngine dialogEngine,
    BehaviorSimulator.BehaviorSimulator behaviorSimulator,
    IEvolutionGateway evolutionGateway,
    IWarmupRealtimeNotifier notifier,
    ILogger<FlowAExecutor> logger)
{
    public async Task ExecuteAsync(Guid instanceId, CancellationToken ct = default)
    {
        var primary = await dbContext.Instances
            .Include(x => x.Profile)
            .FirstOrDefaultAsync(x => x.Id == instanceId, ct)
            ?? throw new ApiException("NOT_FOUND", $"Instance '{instanceId}' was not found.", System.Net.HttpStatusCode.NotFound);

        var supportCandidates = await dbContext.Instances
            .Include(x => x.Profile)
            .Where(x => x.Role == InstanceRole.Support && x.Status != InstanceStatus.Banned && x.Id != instanceId)
            .ToListAsync(ct);

        if (supportCandidates.Count == 0)
        {
            await CreateLogAsync(primary.Id, "FlowAUnavailable", new { Reason = "No support instances available." }, ct);
            return;
        }

        var support = supportCandidates[Random.Shared.Next(supportCandidates.Count)];
        var session = new ConversationSession
        {
            InstanceAId = primary.Id,
            InstanceBId = support.Id,
            FlowType = FlowType.PeerToPeer,
            OpenedAt = DateTimeOffset.UtcNow
        };

        dbContext.ConversationSessions.Add(session);
        await dbContext.SaveChangesAsync(ct);

        try
        {
            var lastResponse = await SendGeneratedMessageAsync(primary, support, session.Id, ct);
            var extraTurns = Random.Shared.Next(3, 6);

            for (var turn = 0; turn < extraTurns; turn++)
            {
                await Task.Delay(TimeSpan.FromSeconds(Random.Shared.Next(45, 121)), ct);

                var sender = turn % 2 == 0 ? support : primary;
                var receiver = turn % 2 == 0 ? primary : support;

                await behaviorSimulator.SimulateReadAsync(sender.PhoneNumber, lastResponse.MessageId, receiver.PhoneNumber, ct);

                if (behaviorSimulator.ShouldGhost())
                {
                    await CreateLogAsync(sender.Id, "Ghosted", new { SessionId = session.Id, Target = receiver.PhoneNumber }, ct);
                    break;
                }

                lastResponse = await SendGeneratedMessageAsync(sender, receiver, session.Id, ct);
            }

            session.TurnCount = await dbContext.Messages.CountAsync(x => x.SessionId == session.Id, ct);
            session.ClosedAt = DateTimeOffset.UtcNow;
            primary.DailyTxCount += session.TurnCount;
            primary.UpdatedAt = DateTimeOffset.UtcNow;

            await CreateLogAsync(primary.Id, "SessionCompleted", new { SessionId = session.Id, FlowType = session.FlowType, session.TurnCount }, ct);
            await dbContext.SaveChangesAsync(ct);

            await notifier.NotifySessionCompletedAsync(new SessionCompletedEvent(session.Id, primary.Id, session.FlowType, session.TurnCount), ct);
        }
        catch (Exception exception)
        {
            primary.Status = InstanceStatus.Error;
            session.ClosedAt = DateTimeOffset.UtcNow;
            await CreateLogAsync(primary.Id, "FlowAError", new { SessionId = session.Id, exception.Message }, ct);
            await dbContext.SaveChangesAsync(ct);
            await notifier.NotifyInstanceStatusChangedAsync(new InstanceStatusChangedEvent(primary.Id, primary.Status), ct);
            logger.LogError(exception, "FlowA failed for instance {InstanceId}", primary.Id);
            throw;
        }
    }

    private async Task<SendMessageResponse> SendGeneratedMessageAsync(Instance sender, Instance receiver, Guid sessionId, CancellationToken ct)
    {
        var senderProfile = sender.Profile ?? throw new ApiException("PROFILE_MISSING", $"Sender profile missing for instance '{sender.Id}'.");
        var receiverProfile = receiver.Profile ?? throw new ApiException("PROFILE_MISSING", $"Receiver profile missing for instance '{receiver.Id}'.");
        var text = await dialogEngine.GenerateReplyAsync(senderProfile, receiverProfile, sessionId, ct);

        await behaviorSimulator.SimulateTypingAsync(sender.PhoneNumber, receiver.PhoneNumber, text, ct);
        var response = await evolutionGateway.SendTextAsync(sender.PhoneNumber, new SendTextRequest(receiver.PhoneNumber, text), ct);

        dbContext.Messages.Add(new Message
        {
            SessionId = sessionId,
            SenderId = sender.Id,
            Content = text
        });

        await CreateLogAsync(sender.Id, "MessageSent", new { SessionId = sessionId, To = receiver.PhoneNumber, response.MessageId }, ct);
        await dbContext.SaveChangesAsync(ct);
        return response;
    }

    private async Task CreateLogAsync(Guid instanceId, string eventType, object detail, CancellationToken ct)
    {
        var log = new WarmupLog
        {
            InstanceId = instanceId,
            EventType = eventType,
            Detail = JsonDocumentFactory.Create(detail),
            OccurredAt = DateTimeOffset.UtcNow
        };

        dbContext.WarmupLogs.Add(log);
        await dbContext.SaveChangesAsync(ct);
        await notifier.NotifyLogEventAsync(new LogEventPayload(instanceId, eventType, log.Detail.RootElement.GetRawText(), log.OccurredAt), ct);
    }
}

public sealed class FlowBExecutor(
    WarmupPlatformDbContext dbContext,
    IEvolutionGateway evolutionGateway,
    IWarmupRealtimeNotifier notifier,
    ILogger<FlowBExecutor> logger)
{
    public async Task ExecuteAsync(Guid instanceId, CancellationToken ct = default)
    {
        var instance = await dbContext.Instances
            .Include(x => x.Profile)
            .FirstOrDefaultAsync(x => x.Id == instanceId, ct)
            ?? throw new ApiException("NOT_FOUND", $"Instance '{instanceId}' was not found.", System.Net.HttpStatusCode.NotFound);

        if (instance.Phase == WarmupPhase.Phase1)
        {
            throw new ApiException("FLOW_B_UNAVAILABLE", "FlowB is available only from Phase2 onwards.");
        }

        var publicEntity = await dbContext.PublicEntities.OrderBy(x => Guid.NewGuid()).FirstOrDefaultAsync(ct)
            ?? throw new ApiException("PUBLIC_ENTITY_NOT_FOUND", "No public entities are available for FlowB.");

        var session = new ConversationSession
        {
            InstanceAId = instance.Id,
            FlowType = FlowType.External,
            OpenedAt = DateTimeOffset.UtcNow
        };

        dbContext.ConversationSessions.Add(session);
        await dbContext.SaveChangesAsync(ct);

        var opening = await evolutionGateway.SendTextAsync(instance.PhoneNumber, new SendTextRequest(publicEntity.PhoneNumber, publicEntity.TriggerKeyword), ct);
        dbContext.Messages.Add(new Message { SessionId = session.Id, SenderId = instance.Id, Content = publicEntity.TriggerKeyword });
        await dbContext.SaveChangesAsync(ct);

        await Task.Delay(TimeSpan.FromSeconds(Random.Shared.Next(60, 181)), ct);

        var followUps = new[] { "1", "info", "opciones" };
        var followUp = followUps[Random.Shared.Next(followUps.Length)];
        await evolutionGateway.SendTextAsync(instance.PhoneNumber, new SendTextRequest(publicEntity.PhoneNumber, followUp), ct);
        dbContext.Messages.Add(new Message { SessionId = session.Id, SenderId = instance.Id, Content = followUp });

        session.TurnCount = 2;
        session.ClosedAt = DateTimeOffset.UtcNow;
        instance.DailyTxCount += session.TurnCount;
        dbContext.WarmupLogs.Add(new WarmupLog
        {
            InstanceId = instance.Id,
            EventType = "FlowBCompleted",
            Detail = JsonDocumentFactory.Create(new { SessionId = session.Id, publicEntity.Name, opening.MessageId })
        });

        await dbContext.SaveChangesAsync(ct);
        await notifier.NotifySessionCompletedAsync(new SessionCompletedEvent(session.Id, instance.Id, FlowType.External, session.TurnCount), ct);
        await notifier.NotifyLogEventAsync(new LogEventPayload(instance.Id, "FlowBCompleted", $"{{\"sessionId\":\"{session.Id}\"}}", DateTimeOffset.UtcNow), ct);
        logger.LogInformation("FlowB executed for instance {InstanceId}", instance.Id);
    }
}
