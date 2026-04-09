using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using WarmupPlatform.FlowExecutors;
using WarmupPlatform.InstanceManager;
using WarmupPlatform.Shared;

namespace WarmupPlatform.Orchestrator;

public static class DependencyInjection
{
    public static IServiceCollection AddOrchestrator(this IServiceCollection services)
    {
        services.AddScoped<OrchestratorConfigService>();
        services.AddScoped<WarmupRampJob>();
        services.AddScoped<DailyResetJob>();
        services.AddSingleton<IWarmupConcurrencyManager, RedisWarmupConcurrencyManager>();
        return services;
    }

    public static void RegisterRecurringJobs()
    {
        RecurringJob.AddOrUpdate<WarmupRampJob>(
            "warmup-ramp-job",
            job => job.ExecuteAsync(CancellationToken.None),
            "*/30 * * * *");

        RecurringJob.AddOrUpdate<DailyResetJob>(
            "daily-reset-job",
            job => job.ExecuteAsync(CancellationToken.None),
            Cron.Daily(0, 1));
    }
}

public sealed class OrchestratorConfigService(WarmupPlatformDbContext dbContext)
{
    public async Task<OrchestratorConfigResponse> GetAsync(CancellationToken ct = default)
        => Map(await GetEntityAsync(ct));

    public async Task<OrchestratorConfig> GetEntityAsync(CancellationToken ct = default)
    {
        var config = await dbContext.OrchestratorConfigs
            .OrderByDescending(x => x.UpdatedAt)
            .FirstOrDefaultAsync(ct);

        if (config is not null)
        {
            return config;
        }

        config = new OrchestratorConfig();
        dbContext.OrchestratorConfigs.Add(config);
        await dbContext.SaveChangesAsync(ct);
        return config;
    }

    public async Task<OrchestratorConfigResponse> UpdateAsync(UpdateOrchestratorConfigRequest request, CancellationToken ct = default)
    {
        var config = await GetEntityAsync(ct);
        config.OperationWindowStart = request.OperationWindowStart;
        config.OperationWindowEnd = request.OperationWindowEnd;
        config.Timezone = request.Timezone.Trim();
        config.GlobalEnabled = request.GlobalEnabled;
        config.MaxConcurrentInstances = request.MaxConcurrentInstances;
        config.Phase1DailyLimit = request.Phase1DailyLimit;
        config.Phase2DailyLimit = request.Phase2DailyLimit;
        config.Phase3DailyLimit = request.Phase3DailyLimit;

        await dbContext.SaveChangesAsync(ct);
        return Map(config);
    }

    public async Task<OrchestratorConfigResponse> ToggleAsync(bool enabled, CancellationToken ct = default)
    {
        var config = await GetEntityAsync(ct);
        config.GlobalEnabled = enabled;
        await dbContext.SaveChangesAsync(ct);
        return Map(config);
    }

    private static OrchestratorConfigResponse Map(OrchestratorConfig config)
        => new(
            config.Id,
            config.OperationWindowStart,
            config.OperationWindowEnd,
            config.Timezone,
            config.GlobalEnabled,
            config.MaxConcurrentInstances,
            config.Phase1DailyLimit,
            config.Phase2DailyLimit,
            config.Phase3DailyLimit,
            config.UpdatedAt);
}

internal sealed class RedisWarmupConcurrencyManager(IConnectionMultiplexer connectionMultiplexer) : IWarmupConcurrencyManager
{
    private const string ActiveCountKey = "warmup:active_count";

    public async Task<IAsyncDisposable?> TryAcquireAsync(int maxConcurrentInstances, CancellationToken ct = default)
    {
        var database = connectionMultiplexer.GetDatabase();
        var current = await database.StringIncrementAsync(ActiveCountKey);
        await database.KeyExpireAsync(ActiveCountKey, TimeSpan.FromHours(2));

        if (current > maxConcurrentInstances)
        {
            await database.StringDecrementAsync(ActiveCountKey);
            return null;
        }

        return new RedisWarmupConcurrencyLease(database);
    }

    private sealed class RedisWarmupConcurrencyLease(IDatabase database) : IAsyncDisposable
    {
        private int _disposed;

        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            await database.StringDecrementAsync(ActiveCountKey);
        }
    }
}

public sealed class WarmupRampJob(
    WarmupPlatformDbContext dbContext,
    OrchestratorConfigService configService,
    ILogger<WarmupRampJob> logger)
{
    public async Task ExecuteAsync(CancellationToken ct = default)
    {
        var config = await configService.GetEntityAsync(ct);
        if (!config.GlobalEnabled)
        {
            logger.LogInformation("Warmup ramp skipped because orchestrator is disabled.");
            return;
        }

        if (!IsInsideOperationWindow(config, DateTimeOffset.UtcNow))
        {
            logger.LogDebug("Warmup ramp skipped because current time is outside operation window.");
            return;
        }

        var instances = await dbContext.Instances
            .Where(x => x.Role == InstanceRole.Primary && x.Status == InstanceStatus.Warming)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(ct);

        foreach (var instance in instances)
        {
            var newPhase = ResolvePhase(instance.CreatedAt, DateTimeOffset.UtcNow);
            if (instance.Phase != newPhase)
            {
                instance.Phase = newPhase;
            }

            var dailyLimit = InstanceService.ResolveDailyLimit(instance.Phase, config);
            if (instance.DailyTxCount >= dailyLimit)
            {
                continue;
            }

            var alreadyScheduled = await dbContext.ConversationSessions.AnyAsync(
                x => x.InstanceAId == instance.Id
                    && x.FlowType == FlowType.PeerToPeer
                    && x.OpenedAt >= DateTimeOffset.UtcNow.AddMinutes(-25)
                    && x.ClosedAt == null,
                ct);

            if (alreadyScheduled)
            {
                continue;
            }

            var delay = TimeSpan.FromMinutes(Random.Shared.Next(0, 21));
            BackgroundJob.Schedule<ConversationJob>(job => job.ExecuteFlowAAsync(instance.Id, CancellationToken.None), delay);
        }

        await dbContext.SaveChangesAsync(ct);
    }

    public static WarmupPhase ResolvePhase(DateTimeOffset createdAt, DateTimeOffset now)
    {
        var totalDays = (now - createdAt).TotalDays;
        if (totalDays <= 3)
        {
            return WarmupPhase.Phase1;
        }

        if (totalDays <= 7)
        {
            return WarmupPhase.Phase2;
        }

        return WarmupPhase.Phase3;
    }

    private static bool IsInsideOperationWindow(OrchestratorConfig config, DateTimeOffset utcNow)
    {
        var timezone = TimeZoneInfo.FindSystemTimeZoneById(config.Timezone);
        var localNow = TimeZoneInfo.ConvertTime(utcNow, timezone);
        var currentTime = TimeOnly.FromDateTime(localNow.DateTime);

        if (config.OperationWindowStart <= config.OperationWindowEnd)
        {
            return currentTime >= config.OperationWindowStart && currentTime <= config.OperationWindowEnd;
        }

        return currentTime >= config.OperationWindowStart || currentTime <= config.OperationWindowEnd;
    }
}

public sealed class DailyResetJob(
    WarmupPlatformDbContext dbContext,
    IWarmupRealtimeNotifier notifier,
    ILogger<DailyResetJob> logger)
{
    public async Task ExecuteAsync(CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var instances = await dbContext.Instances.ToListAsync(ct);
        foreach (var instance in instances)
        {
            instance.DailyTxCount = 0;
            instance.LastDailyReset = now;
        }

        await dbContext.SaveChangesAsync(ct);

        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var totalSessions = await dbContext.ConversationSessions.CountAsync(
            x => x.OpenedAt >= today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            ct);
        var bannedCount = await dbContext.Instances.CountAsync(x => x.Status == InstanceStatus.Banned, ct);
        var readyCount = await dbContext.Instances.CountAsync(x => x.Status == InstanceStatus.Ready, ct);

        await notifier.NotifyDailyStatsUpdatedAsync(new DailyStatsUpdatedEvent(today, totalSessions, bannedCount, readyCount), ct);
        logger.LogInformation("Daily counters reset for {Count} instances.", instances.Count);
    }
}
