using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace WarmupPlatform.InstanceManager;

public static class DependencyInjection
{
    public static IServiceCollection AddInstanceManager(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is required.");

        services.AddDbContext<WarmupPlatformDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly("WarmupPlatform.Api")));

        services.AddScoped<InstanceService>();
        services.AddScoped<PublicEntityService>();
        services.AddScoped<WarmupLogService>();
        services.AddScoped<DashboardService>();

        return services;
    }
}
