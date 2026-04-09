using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarmupPlatform.InstanceManager;
using WarmupPlatform.Shared;

namespace WarmupPlatform.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/entities")]
public sealed class EntitiesController(PublicEntityService publicEntityService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiEnvelope<IReadOnlyList<PublicEntityResponse>>>> GetEntities(CancellationToken ct = default)
        => Ok(ApiEnvelope<IReadOnlyList<PublicEntityResponse>>.Success(await publicEntityService.GetEntitiesAsync(ct)));

    [HttpPost]
    public async Task<ActionResult<ApiEnvelope<PublicEntityResponse>>> CreateEntity([FromBody] CreatePublicEntityRequest request, CancellationToken ct = default)
    {
        var response = await publicEntityService.CreateEntityAsync(request, ct);
        return CreatedAtAction(nameof(GetEntities), new { id = response.Id }, ApiEnvelope<PublicEntityResponse>.Success(response));
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ApiEnvelope<object>>> DeleteEntity(Guid id, CancellationToken ct = default)
    {
        await publicEntityService.DeleteEntityAsync(id, ct);
        return Ok(ApiEnvelope<object>.Success(new { deleted = true }));
    }
}
