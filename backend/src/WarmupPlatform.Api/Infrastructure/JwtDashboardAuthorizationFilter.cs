using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Hangfire.Annotations;
using Hangfire.Dashboard;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using WarmupPlatform.Shared;

namespace WarmupPlatform.Api.Infrastructure;

public sealed class JwtDashboardAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize([NotNull] DashboardContext context)
    {
        var httpContext = context.GetHttpContext();
        var services = httpContext.RequestServices;
        var jwtOptions = services.GetRequiredService<IOptions<JwtOptions>>().Value;

        var token = httpContext.Request.Headers.Authorization.ToString().Replace("Bearer ", string.Empty, StringComparison.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(token))
        {
            token = httpContext.Request.Cookies["warmup_admin_token"] ?? string.Empty;
        }

        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        var handler = new JwtSecurityTokenHandler();
        try
        {
            handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateIssuerSigningKey = true,
                ValidateLifetime = true,
                ValidIssuer = jwtOptions.Issuer,
                ValidAudience = jwtOptions.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Secret)),
                ClockSkew = TimeSpan.FromMinutes(2)
            }, out _);

            return true;
        }
        catch
        {
            return false;
        }
    }
}
