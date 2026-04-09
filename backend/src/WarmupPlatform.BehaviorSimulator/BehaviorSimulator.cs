using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WarmupPlatform.EvolutionAdapter;

namespace WarmupPlatform.BehaviorSimulator;

public static class DependencyInjection
{
    public static IServiceCollection AddBehaviorSimulator(this IServiceCollection services)
    {
        services.AddScoped<BehaviorSimulator>();
        return services;
    }
}

public sealed class BehaviorSimulator(IEvolutionGateway evolutionGateway, ILogger<BehaviorSimulator> logger)
{
    public async Task SimulateTypingAsync(string instanceName, string targetJid, string text, CancellationToken ct = default)
    {
        await evolutionGateway.UpdatePresenceAsync(instanceName, new UpdatePresenceRequest(targetJid, "composing"), ct);
        await Task.Delay(CalculateTypingDelay(text), ct);
        await evolutionGateway.UpdatePresenceAsync(instanceName, new UpdatePresenceRequest(targetJid, "paused"), ct);
        logger.LogDebug("Typing simulation completed for {InstanceName} -> {TargetJid}", instanceName, targetJid);
    }

    public bool ShouldGhost() => Random.Shared.NextDouble() < 0.07;

    public async Task SimulateReadAsync(string instanceName, string messageId, string remoteJid, CancellationToken ct = default)
    {
        await Task.Delay(TimeSpan.FromSeconds(Random.Shared.Next(5, 31)), ct);
        await evolutionGateway.MarkAsReadAsync(instanceName, new MarkAsReadRequest(remoteJid, messageId), ct);
    }

    public static TimeSpan CalculateTypingDelay(string text)
    {
        var seconds = Math.Clamp((int)Math.Ceiling(text.Length / 20.0), 3, 15);
        return TimeSpan.FromSeconds(seconds);
    }
}
