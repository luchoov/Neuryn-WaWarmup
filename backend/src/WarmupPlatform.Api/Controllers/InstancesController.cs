using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarmupPlatform.Api.Services;
using WarmupPlatform.InstanceManager;
using WarmupPlatform.Shared;

namespace WarmupPlatform.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/instances")]
public sealed class InstancesController(InstanceService instanceService, IWarmupRealtimeNotifier notifier) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiEnvelope<CursorPage<InstanceSummaryResponse>>>> GetInstances(
        [FromQuery] InstanceStatus? status,
        [FromQuery] InstanceRole? role,
        [FromQuery] string? cursor,
        [FromQuery] int limit = 20,
        CancellationToken ct = default)
        => Ok(ApiEnvelope<CursorPage<InstanceSummaryResponse>>.Success(await instanceService.GetInstancesAsync(status, role, cursor, limit, ct)));

    [HttpPost]
    public async Task<ActionResult<ApiEnvelope<InstanceSummaryResponse>>> CreateInstance([FromBody] CreateInstanceRequest request, CancellationToken ct = default)
    {
        var response = await instanceService.CreateInstanceAsync(request, ct);
        await notifier.NotifyInstanceStatusChangedAsync(new InstanceStatusChangedEvent(response.Id, response.Status), ct);
        return CreatedAtAction(nameof(GetInstance), new { id = response.Id }, ApiEnvelope<InstanceSummaryResponse>.Success(response));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiEnvelope<InstanceDetailResponse>>> GetInstance(Guid id, CancellationToken ct = default)
        => Ok(ApiEnvelope<InstanceDetailResponse>.Success(await instanceService.GetInstanceAsync(id, ct)));

    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<ApiEnvelope<InstanceSummaryResponse>>> UpdateStatus(Guid id, [FromBody] UpdateInstanceStatusRequest request, CancellationToken ct = default)
    {
        var response = await instanceService.UpdateStatusAsync(id, request.Status, ct);
        await notifier.NotifyInstanceStatusChangedAsync(new InstanceStatusChangedEvent(response.Id, response.Status), ct);
        return Ok(ApiEnvelope<InstanceSummaryResponse>.Success(response));
    }

    [HttpPatch("{id:guid}/profile")]
    public async Task<ActionResult<ApiEnvelope<InstanceSummaryResponse>>> ReassignProfile(Guid id, [FromBody] ReassignInstanceProfileRequest request, CancellationToken ct = default)
        => Ok(ApiEnvelope<InstanceSummaryResponse>.Success(await instanceService.ReassignProfileAsync(id, request.ProfileId, ct)));

    [HttpGet("{id:guid}/sessions")]
    public async Task<ActionResult<ApiEnvelope<IReadOnlyList<ConversationSessionResponse>>>> GetSessions(Guid id, CancellationToken ct = default)
        => Ok(ApiEnvelope<IReadOnlyList<ConversationSessionResponse>>.Success(await instanceService.GetSessionsAsync(id, ct)));

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ApiEnvelope<object>>> DeleteInstance(Guid id, CancellationToken ct = default)
    {
        await instanceService.DeleteInstanceAsync(id, ct);
        return Ok(ApiEnvelope<object>.Success(new { deleted = true }));
    }
}
