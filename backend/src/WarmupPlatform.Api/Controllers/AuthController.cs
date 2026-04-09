using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using WarmupPlatform.Api.Services;
using WarmupPlatform.Shared;

namespace WarmupPlatform.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(IOptions<AdminOptions> adminOptionsAccessor, TokenService tokenService) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public ActionResult<ApiEnvelope<AuthResponse>> Login([FromBody] LoginRequest request, CancellationToken ct = default)
    {
        var adminOptions = adminOptionsAccessor.Value;
        if (!string.Equals(request.Username, adminOptions.Username, StringComparison.Ordinal) ||
            !string.Equals(request.Password, adminOptions.Password, StringComparison.Ordinal))
        {
            return Unauthorized(ApiEnvelope<AuthResponse>.Failure("INVALID_CREDENTIALS", "Invalid username or password."));
        }

        var response = tokenService.CreateToken(request.Username);
        Response.Cookies.Append("warmup_admin_token", response.Token, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps,
            Expires = response.ExpiresAt
        });

        return Ok(ApiEnvelope<AuthResponse>.Success(response));
    }
}
