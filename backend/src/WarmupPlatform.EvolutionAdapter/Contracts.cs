using System.Text.Json.Serialization;
using Refit;

namespace WarmupPlatform.EvolutionAdapter;

public interface IEvolutionApiClient
{
    [Post("/message/sendText/{instanceName}")]
    Task<SendMessageResponse> SendTextAsync(string instanceName, [Body] SendTextRequest body, CancellationToken ct = default);

    [Post("/message/sendMedia/{instanceName}")]
    Task<SendMessageResponse> SendMediaAsync(string instanceName, [Body] SendMediaRequest body, CancellationToken ct = default);

    [Post("/chat/updatePresence/{instanceName}")]
    Task UpdatePresenceAsync(string instanceName, [Body] UpdatePresenceRequest body, CancellationToken ct = default);

    [Post("/chat/markMessageAsRead/{instanceName}")]
    Task MarkAsReadAsync(string instanceName, [Body] MarkAsReadRequest body, CancellationToken ct = default);

    [Post("/group/acceptInviteCode/{instanceName}")]
    Task<JoinGroupResponse> JoinGroupAsync(string instanceName, [Body] JoinGroupRequest body, CancellationToken ct = default);

    [Get("/instance/fetchInstances")]
    Task<List<EvolutionInstanceDto>> FetchInstancesAsync(CancellationToken ct = default);
}

public interface IEvolutionGateway
{
    Task<SendMessageResponse> SendTextAsync(string instanceName, SendTextRequest body, CancellationToken ct = default);
    Task<SendMessageResponse> SendMediaAsync(string instanceName, SendMediaRequest body, CancellationToken ct = default);
    Task UpdatePresenceAsync(string instanceName, UpdatePresenceRequest body, CancellationToken ct = default);
    Task MarkAsReadAsync(string instanceName, MarkAsReadRequest body, CancellationToken ct = default);
    Task<JoinGroupResponse> JoinGroupAsync(string instanceName, JoinGroupRequest body, CancellationToken ct = default);
    Task<IReadOnlyList<EvolutionInstanceDto>> FetchInstancesAsync(CancellationToken ct = default);
}

public sealed record SendTextRequest(
    [property: JsonPropertyName("number")] string Number,
    [property: JsonPropertyName("text")] string Text);

public sealed record SendMediaRequest(
    [property: JsonPropertyName("number")] string Number,
    [property: JsonPropertyName("mediaUrl")] string MediaUrl,
    [property: JsonPropertyName("caption")] string? Caption);

public sealed record UpdatePresenceRequest(
    [property: JsonPropertyName("remoteJid")] string RemoteJid,
    [property: JsonPropertyName("presence")] string Presence);

public sealed record MarkAsReadRequest(
    [property: JsonPropertyName("remoteJid")] string RemoteJid,
    [property: JsonPropertyName("messageId")] string MessageId);

public sealed record JoinGroupRequest([property: JsonPropertyName("inviteCode")] string InviteCode);

public sealed record SendMessageResponse(
    [property: JsonPropertyName("messageId")] string MessageId,
    [property: JsonPropertyName("status")] string Status);

public sealed record JoinGroupResponse(
    [property: JsonPropertyName("groupId")] string GroupId,
    [property: JsonPropertyName("status")] string Status);

public sealed record EvolutionInstanceDto(
    [property: JsonPropertyName("instanceName")] string InstanceName,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("number")] string? Number);
