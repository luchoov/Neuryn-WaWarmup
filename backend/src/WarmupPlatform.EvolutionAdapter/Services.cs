using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Refit;
using WarmupPlatform.Shared;

namespace WarmupPlatform.EvolutionAdapter;

public static class DependencyInjection
{
    public static IServiceCollection AddEvolutionAdapter(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.Configure<EvolutionApiOptions>(configuration.GetSection("EvolutionApi"));

        var options = configuration.GetSection("EvolutionApi").Get<EvolutionApiOptions>() ?? new EvolutionApiOptions();
        var useStub = environment.IsDevelopment()
            && (string.IsNullOrWhiteSpace(options.ApiKey) || string.IsNullOrWhiteSpace(options.BaseUrl));

        if (!useStub)
        {
            if (string.IsNullOrWhiteSpace(options.BaseUrl))
            {
                throw new InvalidOperationException("EvolutionApi:BaseUrl is required outside development fallback mode.");
            }

            services.AddRefitClient<IEvolutionApiClient>()
                .ConfigureHttpClient((serviceProvider, httpClient) =>
                {
                    var settings = serviceProvider.GetRequiredService<IOptions<EvolutionApiOptions>>().Value;
                    httpClient.BaseAddress = new Uri(settings.BaseUrl);
                    if (!string.IsNullOrWhiteSpace(settings.ApiKey))
                    {
                        httpClient.DefaultRequestHeaders.Add("apikey", settings.ApiKey);
                    }
                });

            services.AddScoped<IEvolutionGateway, RefitEvolutionGateway>();
        }
        else
        {
            services.AddSingleton<IEvolutionGateway, DevelopmentEvolutionGateway>();
        }

        return services;
    }
}

internal sealed class RefitEvolutionGateway(IEvolutionApiClient client) : IEvolutionGateway
{
    public async Task<SendMessageResponse> SendTextAsync(string instanceName, SendTextRequest body, CancellationToken ct = default)
        => await client.SendTextAsync(instanceName, body, ct);

    public async Task<SendMessageResponse> SendMediaAsync(string instanceName, SendMediaRequest body, CancellationToken ct = default)
        => await client.SendMediaAsync(instanceName, body, ct);

    public async Task UpdatePresenceAsync(string instanceName, UpdatePresenceRequest body, CancellationToken ct = default)
        => await client.UpdatePresenceAsync(instanceName, body, ct);

    public async Task MarkAsReadAsync(string instanceName, MarkAsReadRequest body, CancellationToken ct = default)
        => await client.MarkAsReadAsync(instanceName, body, ct);

    public async Task<JoinGroupResponse> JoinGroupAsync(string instanceName, JoinGroupRequest body, CancellationToken ct = default)
        => await client.JoinGroupAsync(instanceName, body, ct);

    public async Task<IReadOnlyList<EvolutionInstanceDto>> FetchInstancesAsync(CancellationToken ct = default)
        => await client.FetchInstancesAsync(ct);
}

internal sealed class DevelopmentEvolutionGateway(ILogger<DevelopmentEvolutionGateway> logger) : IEvolutionGateway
{
    public Task<SendMessageResponse> SendTextAsync(string instanceName, SendTextRequest body, CancellationToken ct = default)
    {
        logger.LogInformation("DEV Evolution stub SendTextAsync for {InstanceName} -> {Number}: {Text}", instanceName, body.Number, body.Text);
        return Task.FromResult(new SendMessageResponse(Guid.CreateVersion7().ToString(), "stubbed"));
    }

    public Task<SendMessageResponse> SendMediaAsync(string instanceName, SendMediaRequest body, CancellationToken ct = default)
    {
        logger.LogInformation("DEV Evolution stub SendMediaAsync for {InstanceName} -> {Number}", instanceName, body.Number);
        return Task.FromResult(new SendMessageResponse(Guid.CreateVersion7().ToString(), "stubbed"));
    }

    public Task UpdatePresenceAsync(string instanceName, UpdatePresenceRequest body, CancellationToken ct = default)
    {
        logger.LogDebug("DEV Evolution stub UpdatePresenceAsync for {InstanceName} -> {RemoteJid}: {Presence}", instanceName, body.RemoteJid, body.Presence);
        return Task.CompletedTask;
    }

    public Task MarkAsReadAsync(string instanceName, MarkAsReadRequest body, CancellationToken ct = default)
    {
        logger.LogDebug("DEV Evolution stub MarkAsReadAsync for {InstanceName} -> {RemoteJid}", instanceName, body.RemoteJid);
        return Task.CompletedTask;
    }

    public Task<JoinGroupResponse> JoinGroupAsync(string instanceName, JoinGroupRequest body, CancellationToken ct = default)
    {
        logger.LogInformation("DEV Evolution stub JoinGroupAsync for {InstanceName} with invite code", instanceName);
        return Task.FromResult(new JoinGroupResponse(Guid.CreateVersion7().ToString(), "stubbed"));
    }

    public Task<IReadOnlyList<EvolutionInstanceDto>> FetchInstancesAsync(CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<EvolutionInstanceDto>>(
            [new EvolutionInstanceDto("dev-primary", "connected", "5491112345678")]);
}
