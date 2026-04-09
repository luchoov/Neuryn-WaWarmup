using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarmupPlatform.ProfileManager;
using WarmupPlatform.Shared;

namespace WarmupPlatform.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/profiles")]
public sealed class ProfilesController(SimulationProfileService profileService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiEnvelope<IReadOnlyList<SimulationProfileResponse>>>> GetProfiles(CancellationToken ct = default)
        => Ok(ApiEnvelope<IReadOnlyList<SimulationProfileResponse>>.Success(await profileService.GetProfilesAsync(ct)));

    [HttpPost]
    public async Task<ActionResult<ApiEnvelope<SimulationProfileResponse>>> CreateProfile([FromBody] CreateSimulationProfileRequest request, CancellationToken ct = default)
    {
        var response = await profileService.CreateProfileAsync(request, ct);
        return CreatedAtAction(nameof(GetProfiles), new { id = response.Id }, ApiEnvelope<SimulationProfileResponse>.Success(response));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiEnvelope<SimulationProfileResponse>>> UpdateProfile(Guid id, [FromBody] UpdateSimulationProfileRequest request, CancellationToken ct = default)
        => Ok(ApiEnvelope<SimulationProfileResponse>.Success(await profileService.UpdateProfileAsync(id, request, ct)));

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ApiEnvelope<object>>> DeleteProfile(Guid id, CancellationToken ct = default)
    {
        await profileService.DeleteProfileAsync(id, ct);
        return Ok(ApiEnvelope<object>.Success(new { deleted = true }));
    }
}
