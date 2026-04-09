using Microsoft.Extensions.DependencyInjection;

namespace WarmupPlatform.ProfileManager;

public static class DependencyInjection
{
    public static IServiceCollection AddProfileManager(this IServiceCollection services)
    {
        services.AddScoped<SimulationProfileService>();
        return services;
    }
}
