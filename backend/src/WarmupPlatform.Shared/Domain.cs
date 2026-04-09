using System.Text.Json;

namespace WarmupPlatform.Shared;

public enum InstanceRole
{
    Primary = 0,
    Support = 1
}

public enum InstanceStatus
{
    Idle = 0,
    Warming = 1,
    Ready = 2,
    Banned = 3,
    Error = 4
}

public enum WarmupPhase
{
    Phase1 = 0,
    Phase2 = 1,
    Phase3 = 2
}

public enum FlowType
{
    PeerToPeer = 0,
    External = 1,
    PassiveGroup = 2
}

public sealed class Instance
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string PhoneNumber { get; set; } = string.Empty;
    public InstanceRole Role { get; set; }
    public InstanceStatus Status { get; set; } = InstanceStatus.Idle;
    public WarmupPhase Phase { get; set; } = WarmupPhase.Phase1;
    public int DailyTxCount { get; set; }
    public DateTimeOffset LastDailyReset { get; set; } = DateTimeOffset.UtcNow;
    public Guid ProfileId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public SimulationProfile? Profile { get; set; }
    public ICollection<ConversationSession> SessionsAsPrimary { get; set; } = new List<ConversationSession>();
    public ICollection<ConversationSession> SessionsAsSupport { get; set; } = new List<ConversationSession>();
    public ICollection<Message> Messages { get; set; } = new List<Message>();
    public ICollection<WarmupLog> Logs { get; set; } = new List<WarmupLog>();
}

public sealed class SimulationProfile
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string FullName { get; set; } = string.Empty;
    public int Age { get; set; }
    public string Occupation { get; set; } = string.Empty;
    public int FormalityLevel { get; set; }
    public JsonDocument Interests { get; set; } = JsonSerializer.SerializeToDocument(Array.Empty<string>());
    public string SystemPrompt { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<Instance> Instances { get; set; } = new List<Instance>();
}

public sealed class ConversationSession
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid InstanceAId { get; set; }
    public Guid? InstanceBId { get; set; }
    public FlowType FlowType { get; set; }
    public int TurnCount { get; set; }
    public DateTimeOffset OpenedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ClosedAt { get; set; }

    public Instance? InstanceA { get; set; }
    public Instance? InstanceB { get; set; }
    public ICollection<Message> Messages { get; set; } = new List<Message>();
}

public sealed class Message
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid SessionId { get; set; }
    public Guid SenderId { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTimeOffset SentAt { get; set; } = DateTimeOffset.UtcNow;

    public ConversationSession? Session { get; set; }
    public Instance? Sender { get; set; }
}

public sealed class PublicEntity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string PhoneNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string TriggerKeyword { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
}

public sealed class WarmupLog
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid InstanceId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public JsonDocument Detail { get; set; } = JsonSerializer.SerializeToDocument(new { });
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;

    public Instance? Instance { get; set; }
}

public sealed class OrchestratorConfig
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public TimeOnly OperationWindowStart { get; set; } = new(8, 0);
    public TimeOnly OperationWindowEnd { get; set; } = new(23, 0);
    public string Timezone { get; set; } = "America/Argentina/Cordoba";
    public bool GlobalEnabled { get; set; } = true;
    public int MaxConcurrentInstances { get; set; } = 10;
    public int Phase1DailyLimit { get; set; } = 5;
    public int Phase2DailyLimit { get; set; } = 15;
    public int Phase3DailyLimit { get; set; } = 40;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public static class JsonDocumentFactory
{
    public static JsonDocument Create<T>(T value)
        => JsonSerializer.SerializeToDocument(value);

    public static string[] ToStringArray(JsonDocument? document)
    {
        if (document is null)
        {
            return [];
        }

        try
        {
            return document.Deserialize<string[]>() ?? [];
        }
        catch
        {
            return [];
        }
    }
}
