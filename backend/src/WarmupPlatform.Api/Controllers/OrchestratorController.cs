using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarmupPlatform.Orchestrator;
using WarmupPlatform.Shared;

namespace WarmupPlatform.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/orchestrator")]
public sealed class OrchestratorController(OrchestratorConfigService configService) : ControllerBase
{
    [HttpGet("config")]
    public async Task<ActionResult<ApiEnvelope<OrchestratorConfigResponse>>> GetConfig(CancellationToken ct = default)
        => Ok(ApiEnvelope<OrchestratorConfigResponse>.Success(await configService.GetAsync(ct)));

    [HttpPut("config")]
    public async Task<ActionResult<ApiEnvelope<OrchestratorConfigResponse>>> UpdateConfig([FromBody] UpdateOrchestratorConfigRequest request, CancellationToken ct = default)
        => Ok(ApiEnvelope<OrchestratorConfigResponse>.Success(await configService.UpdateAsync(request, ct)));

    [HttpPost("toggle")]
    public async Task<ActionResult<ApiEnvelope<OrchestratorConfigResponse>>> Toggle([FromBody] ToggleOrchestratorRequest request, CancellationToken ct = default)
        => Ok(ApiEnvelope<OrchestratorConfigResponse>.Success(await configService.ToggleAsync(request.Enabled, ct)));
}
