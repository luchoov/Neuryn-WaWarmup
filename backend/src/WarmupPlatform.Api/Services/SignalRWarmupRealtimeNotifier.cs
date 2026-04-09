using Microsoft.AspNetCore.SignalR;
using WarmupPlatform.Api.Hubs;
using WarmupPlatform.Shared;

namespace WarmupPlatform.Api.Services;

public sealed class SignalRWarmupRealtimeNotifier(IHubContext<WarmupHub> hubContext) : IWarmupRealtimeNotifier
{
    public async Task NotifyInstanceStatusChangedAsync(InstanceStatusChangedEvent payload, CancellationToken ct = default)
    {
        await hubContext.Clients.Group(WarmupHub.GetInstanceGroup(payload.InstanceId)).SendAsync(WarmupHubEventNames.InstanceStatusChanged, payload, ct);
        await hubContext.Clients.Group(WarmupHub.DashboardGroup).SendAsync(WarmupHubEventNames.InstanceStatusChanged, payload, ct);
    }

    public async Task NotifySessionCompletedAsync(SessionCompletedEvent payload, CancellationToken ct = default)
    {
        await hubContext.Clients.Group(WarmupHub.GetInstanceGroup(payload.InstanceId)).SendAsync(WarmupHubEventNames.SessionCompleted, payload, ct);
        await hubContext.Clients.Group(WarmupHub.DashboardGroup).SendAsync(WarmupHubEventNames.SessionCompleted, payload, ct);
    }

    public async Task NotifyLogEventAsync(LogEventPayload payload, CancellationToken ct = default)
    {
        await hubContext.Clients.Group(WarmupHub.GetInstanceGroup(payload.InstanceId)).SendAsync(WarmupHubEventNames.LogEvent, payload, ct);
        await hubContext.Clients.Group(WarmupHub.DashboardGroup).SendAsync(WarmupHubEventNames.LogEvent, payload, ct);
    }

    public async Task NotifyDailyStatsUpdatedAsync(DailyStatsUpdatedEvent payload, CancellationToken ct = default)
        => await hubContext.Clients.Group(WarmupHub.DashboardGroup).SendAsync(WarmupHubEventNames.DailyStatsUpdated, payload, ct);
}
