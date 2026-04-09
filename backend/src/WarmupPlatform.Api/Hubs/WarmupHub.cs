using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace WarmupPlatform.Api.Hubs;

[Authorize]
public sealed class WarmupHub : Hub
{
    public const string DashboardGroup = "dashboard";

    public static string GetInstanceGroup(Guid instanceId) => $"instance:{instanceId}";

    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, DashboardGroup);
        await base.OnConnectedAsync();
    }

    public async Task SubscribeDashboard(CancellationToken ct = default)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, DashboardGroup, ct);
    }

    public async Task SubscribeInstance(Guid instanceId, CancellationToken ct = default)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, GetInstanceGroup(instanceId), ct);
    }
}
