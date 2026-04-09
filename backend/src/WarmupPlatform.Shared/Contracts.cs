using System.ComponentModel.DataAnnotations;
using System.Net;

namespace WarmupPlatform.Shared;

public sealed record ApiEnvelope<T>(T? Data, ApiError? Error)
{
    public static ApiEnvelope<T> Success(T data) => new(data, null);
    public static ApiEnvelope<T> Failure(string code, string message) => new(default, new ApiError(code, message));
}

public sealed record ApiError(string Code, string Message);

public sealed class ApiException(string code, string message, HttpStatusCode statusCode = HttpStatusCode.BadRequest) : Exception(message)
{
    public string Code { get; } = code;
    public HttpStatusCode StatusCode { get; } = statusCode;
}

public sealed record CursorPage<T>(IReadOnlyList<T> Items, string? NextCursor);

public sealed class LoginRequest
{
    [Required, MinLength(3)]
    public string Username { get; init; } = string.Empty;

    [Required, MinLength(6)]
    public string Password { get; init; } = string.Empty;
}

public sealed record AuthResponse(string Token, DateTimeOffset ExpiresAt, string Role);

public sealed class CreateInstanceRequest
{
    [Required, Phone]
    public string PhoneNumber { get; init; } = string.Empty;

    public InstanceRole Role { get; init; }

    public Guid ProfileId { get; init; }

    public InstanceStatus? Status { get; init; }
}

public sealed record UpdateInstanceStatusRequest(InstanceStatus Status);

public sealed record ReassignInstanceProfileRequest(Guid ProfileId);

public sealed class CreateSimulationProfileRequest
{
    [Required, MinLength(3)]
    public string FullName { get; init; } = string.Empty;

    [Range(18, 100)]
    public int Age { get; init; }

    [Required, MinLength(2)]
    public string Occupation { get; init; } = string.Empty;

    [Range(1, 5)]
    public int FormalityLevel { get; init; }

    public IReadOnlyList<string> Interests { get; init; } = Array.Empty<string>();

    [Required, MinLength(10)]
    public string SystemPrompt { get; init; } = string.Empty;
}

public sealed class UpdateSimulationProfileRequest
{
    [Required, MinLength(3)]
    public string FullName { get; init; } = string.Empty;

    [Range(18, 100)]
    public int Age { get; init; }

    [Required, MinLength(2)]
    public string Occupation { get; init; } = string.Empty;

    [Range(1, 5)]
    public int FormalityLevel { get; init; }

    public IReadOnlyList<string> Interests { get; init; } = Array.Empty<string>();

    [Required, MinLength(10)]
    public string SystemPrompt { get; init; } = string.Empty;
}

public sealed class CreatePublicEntityRequest
{
    [Required, Phone]
    public string PhoneNumber { get; init; } = string.Empty;

    [Required, MinLength(2)]
    public string Name { get; init; } = string.Empty;

    [Required, MinLength(1)]
    public string TriggerKeyword { get; init; } = string.Empty;

    [Required, MinLength(2)]
    public string Category { get; init; } = string.Empty;
}

public sealed class UpdateOrchestratorConfigRequest
{
    [Required]
    public TimeOnly OperationWindowStart { get; init; }

    [Required]
    public TimeOnly OperationWindowEnd { get; init; }

    [Required, MinLength(3)]
    public string Timezone { get; init; } = string.Empty;

    public bool GlobalEnabled { get; init; }

    [Range(1, 200)]
    public int MaxConcurrentInstances { get; init; }

    [Range(1, 1000)]
    public int Phase1DailyLimit { get; init; }

    [Range(1, 1000)]
    public int Phase2DailyLimit { get; init; }

    [Range(1, 1000)]
    public int Phase3DailyLimit { get; init; }
}

public sealed record ToggleOrchestratorRequest(bool Enabled);

public sealed record InstanceSummaryResponse(
    Guid Id,
    string PhoneNumber,
    InstanceRole Role,
    InstanceStatus Status,
    WarmupPhase Phase,
    int DailyTxCount,
    int DailyTxLimit,
    Guid ProfileId,
    string ProfileName,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record InstanceDetailResponse(
    Guid Id,
    string PhoneNumber,
    InstanceRole Role,
    InstanceStatus Status,
    WarmupPhase Phase,
    int DailyTxCount,
    int DailyTxLimit,
    Guid ProfileId,
    string ProfileName,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<WarmupLogResponse> RecentLogs);

public sealed record SimulationProfileResponse(
    Guid Id,
    string FullName,
    int Age,
    string Occupation,
    int FormalityLevel,
    IReadOnlyList<string> Interests,
    string SystemPrompt,
    DateTimeOffset CreatedAt);

public sealed record PublicEntityResponse(Guid Id, string PhoneNumber, string Name, string TriggerKeyword, string Category);

public sealed record WarmupLogResponse(Guid Id, Guid InstanceId, string EventType, string DetailJson, DateTimeOffset OccurredAt);

public sealed record ConversationSessionResponse(
    Guid Id,
    Guid InstanceAId,
    Guid? InstanceBId,
    FlowType FlowType,
    int TurnCount,
    DateTimeOffset OpenedAt,
    DateTimeOffset? ClosedAt);

public sealed record OrchestratorConfigResponse(
    Guid Id,
    TimeOnly OperationWindowStart,
    TimeOnly OperationWindowEnd,
    string Timezone,
    bool GlobalEnabled,
    int MaxConcurrentInstances,
    int Phase1DailyLimit,
    int Phase2DailyLimit,
    int Phase3DailyLimit,
    DateTimeOffset UpdatedAt);

public sealed record DashboardStatsResponse(
    int Total,
    int Idle,
    int Warming,
    int Ready,
    int Banned,
    int TodaySessions,
    int BannedToday,
    IReadOnlyList<DailySessionPointResponse> SessionsByDay);

public sealed record DailySessionPointResponse(DateOnly Date, int TotalSessions);

public sealed record InstanceStatusChangedEvent(Guid InstanceId, InstanceStatus NewStatus);
public sealed record SessionCompletedEvent(Guid SessionId, Guid InstanceId, FlowType FlowType, int TurnCount);
public sealed record LogEventPayload(Guid InstanceId, string EventType, string Detail, DateTimeOffset OccurredAt);
public sealed record DailyStatsUpdatedEvent(DateOnly Date, int TotalSessions, int BannedCount, int ReadyCount);

public sealed class JwtOptions
{
    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = "WarmupPlatform";
    public string Audience { get; set; } = "WarmupPlatform.Admin";
    public int ExpirationMinutes { get; set; } = 720;
}

public sealed class FrontendOptions
{
    public string Url { get; set; } = "http://localhost:3000";
}

public sealed class AdminOptions
{
    public string Username { get; set; } = "admin";
    public string Password { get; set; } = "WarmupAdmin123!";
    public string Role { get; set; } = "admin";
}

public sealed class EvolutionApiOptions
{
    public string BaseUrl { get; set; } = "http://evolution-api:8080";
    public string ApiKey { get; set; } = string.Empty;
}

public sealed class GeminiOptions
{
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gemini-2.0-flash";
    public int MaxOutputTokens { get; set; } = 150;
}

public interface IWarmupRealtimeNotifier
{
    Task NotifyInstanceStatusChangedAsync(InstanceStatusChangedEvent payload, CancellationToken ct = default);
    Task NotifySessionCompletedAsync(SessionCompletedEvent payload, CancellationToken ct = default);
    Task NotifyLogEventAsync(LogEventPayload payload, CancellationToken ct = default);
    Task NotifyDailyStatsUpdatedAsync(DailyStatsUpdatedEvent payload, CancellationToken ct = default);
}

public interface IWarmupConcurrencyManager
{
    Task<IAsyncDisposable?> TryAcquireAsync(int maxConcurrentInstances, CancellationToken ct = default);
}

public static class WarmupHubEventNames
{
    public const string InstanceStatusChanged = "InstanceStatusChanged";
    public const string SessionCompleted = "SessionCompleted";
    public const string LogEvent = "LogEvent";
    public const string DailyStatsUpdated = "DailyStatsUpdated";
}
