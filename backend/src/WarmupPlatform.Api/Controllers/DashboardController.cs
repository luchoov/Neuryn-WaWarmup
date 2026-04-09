using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarmupPlatform.InstanceManager;
using WarmupPlatform.Shared;

namespace WarmupPlatform.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/dashboard")]
public sealed class DashboardController(DashboardService dashboardService) : ControllerBase
{
    [HttpGet("stats")]
    public async Task<ActionResult<ApiEnvelope<DashboardStatsResponse>>> GetStats(CancellationToken ct = default)
        => Ok(ApiEnvelope<DashboardStatsResponse>.Success(await dashboardService.GetStatsAsync(ct)));
}
