using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WarmupPlatform.Shared;

namespace WarmupPlatform.InstanceManager;

public sealed class InstanceService(WarmupPlatformDbContext dbContext, ILogger<InstanceService> logger)
{
    public async Task<CursorPage<InstanceSummaryResponse>> GetInstancesAsync(
        InstanceStatus? status,
        InstanceRole? role,
        string? cursor,
        int pageSize,
        CancellationToken ct = default)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = dbContext.Instances
            .AsNoTracking()
            .Include(x => x.Profile)
            .OrderByDescending(x => x.CreatedAt)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        if (role.HasValue)
        {
            query = query.Where(x => x.Role == role.Value);
        }

        var cursorCreatedAt = DecodeCursor(cursor);
        if (cursorCreatedAt.HasValue)
        {
            query = query.Where(x => x.CreatedAt < cursorCreatedAt.Value);
        }

        var items = await query.Take(pageSize + 1).ToListAsync(ct);
        var config = await GetOrchestratorConfigAsync(ct);
        var hasMore = items.Count > pageSize;
        if (hasMore)
        {
            items = items.Take(pageSize).ToList();
        }

        var mappedItems = items.Select(x => MapInstanceSummary(x, config)).ToList();
        var nextCursor = hasMore ? EncodeCursor(items[^1].CreatedAt) : null;

        return new CursorPage<InstanceSummaryResponse>(mappedItems, nextCursor);
    }

    public async Task<InstanceDetailResponse> GetInstanceAsync(Guid id, CancellationToken ct = default)
    {
        var instance = await dbContext.Instances
            .AsNoTracking()
            .Include(x => x.Profile)
            .FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new ApiException("NOT_FOUND", $"Instance '{id}' was not found.", System.Net.HttpStatusCode.NotFound);

        var logEntities = await dbContext.WarmupLogs
            .AsNoTracking()
            .Where(x => x.InstanceId == id)
            .OrderByDescending(x => x.OccurredAt)
            .Take(20)
            .ToListAsync(ct);
        var logs = logEntities
            .Select(x => new WarmupLogResponse(x.Id, x.InstanceId, x.EventType, x.Detail.RootElement.GetRawText(), x.OccurredAt))
            .ToList();

        var config = await GetOrchestratorConfigAsync(ct);
        return new InstanceDetailResponse(
            instance.Id,
            instance.PhoneNumber,
            instance.Role,
            instance.Status,
            instance.Phase,
            instance.DailyTxCount,
            ResolveDailyLimit(instance.Phase, config),
            instance.ProfileId,
            instance.Profile?.FullName ?? "Unassigned",
            instance.CreatedAt,
            instance.UpdatedAt,
            logs);
    }

    public async Task<InstanceSummaryResponse> CreateInstanceAsync(CreateInstanceRequest request, CancellationToken ct = default)
    {
        var normalizedPhone = NormalizePhone(request.PhoneNumber);
        var profile = await dbContext.SimulationProfiles.FirstOrDefaultAsync(x => x.Id == request.ProfileId, ct)
            ?? throw new ApiException("PROFILE_NOT_FOUND", $"Profile '{request.ProfileId}' was not found.", System.Net.HttpStatusCode.NotFound);

        var exists = await dbContext.Instances.AnyAsync(x => x.PhoneNumber == normalizedPhone, ct);
        if (exists)
        {
            throw new ApiException("PHONE_ALREADY_EXISTS", $"Phone number '{normalizedPhone}' is already registered.");
        }

        var instance = new Instance
        {
            PhoneNumber = normalizedPhone,
            Role = request.Role,
            Status = request.Status ?? (request.Role == InstanceRole.Primary ? InstanceStatus.Warming : InstanceStatus.Idle),
            Phase = WarmupPhase.Phase1,
            ProfileId = request.ProfileId,
            LastDailyReset = DateTimeOffset.UtcNow
        };

        dbContext.Instances.Add(instance);
        dbContext.WarmupLogs.Add(new WarmupLog
        {
            InstanceId = instance.Id,
            EventType = "InstanceCreated",
            Detail = JsonDocumentFactory.Create(new { instance.PhoneNumber, instance.Role, instance.Status, profile.FullName })
        });

        await dbContext.SaveChangesAsync(ct);
        logger.LogInformation("Created instance {InstanceId} for phone {PhoneNumber}", instance.Id, instance.PhoneNumber);

        var config = await GetOrchestratorConfigAsync(ct);
        return MapInstanceSummary(instance, profile.FullName, config);
    }

    public async Task<InstanceSummaryResponse> UpdateStatusAsync(Guid id, InstanceStatus status, CancellationToken ct = default)
    {
        var instance = await dbContext.Instances.Include(x => x.Profile).FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new ApiException("NOT_FOUND", $"Instance '{id}' was not found.", System.Net.HttpStatusCode.NotFound);

        instance.Status = status;
        instance.UpdatedAt = DateTimeOffset.UtcNow;

        dbContext.WarmupLogs.Add(new WarmupLog
        {
            InstanceId = instance.Id,
            EventType = "StatusChanged",
            Detail = JsonDocumentFactory.Create(new { instance.Status })
        });

        await dbContext.SaveChangesAsync(ct);
        var config = await GetOrchestratorConfigAsync(ct);
        return MapInstanceSummary(instance, instance.Profile?.FullName ?? "Unassigned", config);
    }

    public async Task<InstanceSummaryResponse> ReassignProfileAsync(Guid id, Guid profileId, CancellationToken ct = default)
    {
        var instance = await dbContext.Instances.Include(x => x.Profile).FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new ApiException("NOT_FOUND", $"Instance '{id}' was not found.", System.Net.HttpStatusCode.NotFound);
        var profile = await dbContext.SimulationProfiles.FirstOrDefaultAsync(x => x.Id == profileId, ct)
            ?? throw new ApiException("PROFILE_NOT_FOUND", $"Profile '{profileId}' was not found.", System.Net.HttpStatusCode.NotFound);

        instance.ProfileId = profileId;
        instance.UpdatedAt = DateTimeOffset.UtcNow;

        dbContext.WarmupLogs.Add(new WarmupLog
        {
            InstanceId = instance.Id,
            EventType = "ProfileReassigned",
            Detail = JsonDocumentFactory.Create(new { ProfileId = profileId, profile.FullName })
        });

        await dbContext.SaveChangesAsync(ct);
        var config = await GetOrchestratorConfigAsync(ct);
        return MapInstanceSummary(instance, profile.FullName, config);
    }

    public async Task DeleteInstanceAsync(Guid id, CancellationToken ct = default)
    {
        var instance = await dbContext.Instances
            .Include(x => x.SessionsAsPrimary)
            .Include(x => x.SessionsAsSupport)
            .Include(x => x.Messages)
            .Include(x => x.Logs)
            .FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new ApiException("NOT_FOUND", $"Instance '{id}' was not found.", System.Net.HttpStatusCode.NotFound);

        if (instance.SessionsAsPrimary.Count > 0 || instance.SessionsAsSupport.Count > 0 || instance.Messages.Count > 0)
        {
            throw new ApiException("INSTANCE_HAS_ACTIVITY", "Instances with existing sessions or messages cannot be deleted.");
        }

        dbContext.Instances.Remove(instance);
        await dbContext.SaveChangesAsync(ct);
        logger.LogInformation("Deleted instance {InstanceId}", id);
    }

    public async Task<IReadOnlyList<ConversationSessionResponse>> GetSessionsAsync(Guid instanceId, CancellationToken ct = default)
    {
        await EnsureInstanceExistsAsync(instanceId, ct);

        return await dbContext.ConversationSessions
            .AsNoTracking()
            .Where(x => x.InstanceAId == instanceId || x.InstanceBId == instanceId)
            .OrderByDescending(x => x.OpenedAt)
            .Take(100)
            .Select(x => new ConversationSessionResponse(x.Id, x.InstanceAId, x.InstanceBId, x.FlowType, x.TurnCount, x.OpenedAt, x.ClosedAt))
            .ToListAsync(ct);
    }

    public async Task<Instance> GetTrackedInstanceAsync(Guid id, CancellationToken ct = default)
        => await dbContext.Instances.Include(x => x.Profile).FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new ApiException("NOT_FOUND", $"Instance '{id}' was not found.", System.Net.HttpStatusCode.NotFound);

    public async Task<OrchestratorConfig> GetOrchestratorConfigAsync(CancellationToken ct = default)
    {
        var config = await dbContext.OrchestratorConfigs.AsNoTracking().OrderByDescending(x => x.UpdatedAt).FirstOrDefaultAsync(ct);
        return config ?? new OrchestratorConfig();
    }

    public static int ResolveDailyLimit(WarmupPhase phase, OrchestratorConfig config)
        => phase switch
        {
            WarmupPhase.Phase1 => config.Phase1DailyLimit,
            WarmupPhase.Phase2 => config.Phase2DailyLimit,
            _ => config.Phase3DailyLimit
        };

    private async Task EnsureInstanceExistsAsync(Guid id, CancellationToken ct)
    {
        if (!await dbContext.Instances.AnyAsync(x => x.Id == id, ct))
        {
            throw new ApiException("NOT_FOUND", $"Instance '{id}' was not found.", System.Net.HttpStatusCode.NotFound);
        }
    }

    private static string NormalizePhone(string phoneNumber)
        => new(phoneNumber.Where(char.IsDigit).ToArray());

    private static string EncodeCursor(DateTimeOffset createdAt)
        => Convert.ToBase64String(Encoding.UTF8.GetBytes(createdAt.ToUnixTimeMilliseconds().ToString()));

    private static DateTimeOffset? DecodeCursor(string? cursor)
    {
        if (string.IsNullOrWhiteSpace(cursor))
        {
            return null;
        }

        try
        {
            var raw = Encoding.UTF8.GetString(Convert.FromBase64String(cursor));
            return DateTimeOffset.FromUnixTimeMilliseconds(long.Parse(raw));
        }
        catch
        {
            return null;
        }
    }

    private static InstanceSummaryResponse MapInstanceSummary(Instance instance, OrchestratorConfig config)
        => MapInstanceSummary(instance, instance.Profile?.FullName ?? "Unassigned", config);

    private static InstanceSummaryResponse MapInstanceSummary(Instance instance, string profileName, OrchestratorConfig config)
        => new(
            instance.Id,
            instance.PhoneNumber,
            instance.Role,
            instance.Status,
            instance.Phase,
            instance.DailyTxCount,
            ResolveDailyLimit(instance.Phase, config),
            instance.ProfileId,
            profileName,
            instance.CreatedAt,
            instance.UpdatedAt);
}

public sealed class PublicEntityService(WarmupPlatformDbContext dbContext, ILogger<PublicEntityService> logger)
{
    public async Task<IReadOnlyList<PublicEntityResponse>> GetEntitiesAsync(CancellationToken ct = default)
        => await dbContext.PublicEntities
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new PublicEntityResponse(x.Id, x.PhoneNumber, x.Name, x.TriggerKeyword, x.Category))
            .ToListAsync(ct);

    public async Task<PublicEntityResponse> CreateEntityAsync(CreatePublicEntityRequest request, CancellationToken ct = default)
    {
        var phoneNumber = new string(request.PhoneNumber.Where(char.IsDigit).ToArray());

        if (await dbContext.PublicEntities.AnyAsync(x => x.PhoneNumber == phoneNumber, ct))
        {
            throw new ApiException("ENTITY_PHONE_EXISTS", $"Entity phone '{phoneNumber}' already exists.");
        }

        var entity = new PublicEntity
        {
            PhoneNumber = phoneNumber,
            Name = request.Name.Trim(),
            TriggerKeyword = request.TriggerKeyword.Trim(),
            Category = request.Category.Trim()
        };

        dbContext.PublicEntities.Add(entity);
        await dbContext.SaveChangesAsync(ct);
        logger.LogInformation("Created public entity {EntityId}", entity.Id);
        return new PublicEntityResponse(entity.Id, entity.PhoneNumber, entity.Name, entity.TriggerKeyword, entity.Category);
    }

    public async Task DeleteEntityAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await dbContext.PublicEntities.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new ApiException("NOT_FOUND", $"Entity '{id}' was not found.", System.Net.HttpStatusCode.NotFound);

        dbContext.PublicEntities.Remove(entity);
        await dbContext.SaveChangesAsync(ct);
    }
}

public sealed class WarmupLogService(WarmupPlatformDbContext dbContext)
{
    public async Task<IReadOnlyList<WarmupLogResponse>> GetLogsAsync(Guid? instanceId, string? eventType, int limit, CancellationToken ct = default)
    {
        limit = Math.Clamp(limit, 1, 200);

        var query = dbContext.WarmupLogs.AsNoTracking().OrderByDescending(x => x.OccurredAt).AsQueryable();

        if (instanceId.HasValue)
        {
            query = query.Where(x => x.InstanceId == instanceId.Value);
        }

        if (!string.IsNullOrWhiteSpace(eventType))
        {
            query = query.Where(x => x.EventType == eventType);
        }

        var logEntities = await query
            .Take(limit)
            .ToListAsync(ct);
        return logEntities
            .Select(x => new WarmupLogResponse(x.Id, x.InstanceId, x.EventType, x.Detail.RootElement.GetRawText(), x.OccurredAt))
            .ToList();
    }
}

public sealed class DashboardService(WarmupPlatformDbContext dbContext)
{
    public async Task<DashboardStatsResponse> GetStatsAsync(CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var startDate = today.AddDays(-6);
        var startDateTime = startDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var total = await dbContext.Instances.CountAsync(ct);
        var idle = await dbContext.Instances.CountAsync(x => x.Status == InstanceStatus.Idle, ct);
        var warming = await dbContext.Instances.CountAsync(x => x.Status == InstanceStatus.Warming, ct);
        var ready = await dbContext.Instances.CountAsync(x => x.Status == InstanceStatus.Ready, ct);
        var banned = await dbContext.Instances.CountAsync(x => x.Status == InstanceStatus.Banned, ct);

        var todayStart = today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var todaySessions = await dbContext.ConversationSessions.CountAsync(x => x.OpenedAt >= todayStart, ct);
        var bannedStatusLogs = await dbContext.WarmupLogs
            .AsNoTracking()
            .Where(x => x.EventType == "StatusChanged" && x.OccurredAt >= todayStart)
            .Select(x => x.Detail)
            .ToListAsync(ct);
        var bannedToday = bannedStatusLogs.Count(
            x => x.RootElement.TryGetProperty("Status", out var status)
                && string.Equals(status.GetString(), InstanceStatus.Banned.ToString(), StringComparison.OrdinalIgnoreCase));

        var grouped = await dbContext.ConversationSessions
            .Where(x => x.OpenedAt >= startDateTime)
            .GroupBy(x => DateOnly.FromDateTime(x.OpenedAt.UtcDateTime))
            .Select(group => new DailySessionPointResponse(group.Key, group.Count()))
            .ToListAsync(ct);

        var dictionary = grouped.ToDictionary(x => x.Date, x => x.TotalSessions);
        var points = Enumerable.Range(0, 7)
            .Select(offset => startDate.AddDays(offset))
            .Select(date => new DailySessionPointResponse(date, dictionary.GetValueOrDefault(date)))
            .ToList();

        return new DashboardStatsResponse(total, idle, warming, ready, banned, todaySessions, bannedToday, points);
    }
}
