using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarmupPlatform.InstanceManager;
using WarmupPlatform.Shared;

namespace WarmupPlatform.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/logs")]
public sealed class LogsController(WarmupLogService warmupLogService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiEnvelope<IReadOnlyList<WarmupLogResponse>>>> GetLogs(
        [FromQuery] Guid? instanceId,
        [FromQuery] string? eventType,
        [FromQuery] int limit = 100,
        CancellationToken ct = default)
        => Ok(ApiEnvelope<IReadOnlyList<WarmupLogResponse>>.Success(await warmupLogService.GetLogsAsync(instanceId, eventType, limit, ct)));
}
