using System.Text;
using System.Text.Json.Serialization;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using StackExchange.Redis;
using WarmupPlatform.Api.Hubs;
using WarmupPlatform.Api.Infrastructure;
using WarmupPlatform.Api.Services;
using WarmupPlatform.BehaviorSimulator;
using WarmupPlatform.DialogEngine;
using WarmupPlatform.EvolutionAdapter;
using WarmupPlatform.FlowExecutors;
using WarmupPlatform.InstanceManager;
using WarmupPlatform.Orchestrator;
using WarmupPlatform.ProfileManager;
using WarmupPlatform.Shared;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
builder.Services.Configure<FrontendOptions>(builder.Configuration.GetSection("Frontend"));
builder.Services.Configure<AdminOptions>(builder.Configuration.GetSection("Admin"));

var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwtOptions.Secret))
{
    throw new InvalidOperationException("Jwt:Secret is required.");
}

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState.Values
            .SelectMany(x => x.Errors)
            .Select(x => x.ErrorMessage)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToArray();

        return new BadRequestObjectResult(ApiEnvelope<object>.Failure("VALIDATION_ERROR", string.Join(" ", errors.DefaultIfEmpty("The request payload is invalid."))));
    };
});

// 1. DbContext registration lives inside the module extension.
builder.Services.AddInstanceManager(builder.Configuration);

// 2. Redis.
var redisConnectionString = builder.Configuration.GetConnectionString("Redis")
    ?? throw new InvalidOperationException("ConnectionStrings:Redis is required.");
builder.Services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConnectionString));

// 3. Hangfire with PostgreSQL storage.
var postgresConnectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default is required.");
builder.Services.AddHangfire(configuration => configuration
    .UseRecommendedSerializerSettings()
    .UsePostgreSqlStorage(storage =>
        storage.UseNpgsqlConnection(postgresConnectionString)));
builder.Services.AddHangfireServer(options => options.WorkerCount = 5);

// 4. SignalR.
builder.Services.AddSignalR()
    .AddJsonProtocol(options =>
    {
        options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// 5. Refit clients are registered inside the EvolutionAdapter module.
builder.Services.AddEvolutionAdapter(builder.Configuration, builder.Environment);

// 6. Remaining modules.
builder.Services.AddProfileManager();
builder.Services.AddDialogEngine(builder.Configuration, builder.Environment);
builder.Services.AddBehaviorSimulator();
builder.Services.AddFlowExecutors();
builder.Services.AddOrchestrator();

builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<DevelopmentSeedService>();
builder.Services.AddSingleton<IWarmupRealtimeNotifier, SignalRWarmupRealtimeNotifier>();

builder.Services.AddCors(options =>
{
    var frontendUrl = builder.Configuration.GetSection("Frontend").Get<FrontendOptions>()?.Url
        ?? builder.Configuration["FRONTEND_URL"]
        ?? "http://localhost:3000";

    options.AddPolicy("frontend", policy =>
    {
        policy.WithOrigins(frontendUrl)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Secret)),
            ClockSkew = TimeSpan.FromMinutes(2)
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"].ToString();
                if (!string.IsNullOrWhiteSpace(accessToken) && context.HttpContext.Request.Path.StartsWithSegments("/hubs/warmup"))
                {
                    context.Token = accessToken;
                }
                else if (string.IsNullOrWhiteSpace(context.Token))
                {
                    context.Token = context.Request.Cookies["warmup_admin_token"];
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build());

var app = builder.Build();

app.UseMiddleware<ApiExceptionMiddleware>();
app.UseCors("frontend");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// 7. Hangfire dashboard protected by JWT.
app.MapHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = [new JwtDashboardAuthorizationFilter()]
});

// 8. SignalR hub.
app.MapHub<WarmupHub>("/hubs/warmup");

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var seedService = scope.ServiceProvider.GetRequiredService<DevelopmentSeedService>();
    await seedService.SeedAsync();
}

WarmupPlatform.Orchestrator.DependencyInjection.RegisterRecurringJobs();

app.Run();

public partial class Program;
