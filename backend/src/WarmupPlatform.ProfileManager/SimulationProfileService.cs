using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WarmupPlatform.InstanceManager;
using WarmupPlatform.Shared;

namespace WarmupPlatform.ProfileManager;

public sealed class SimulationProfileService(WarmupPlatformDbContext dbContext, ILogger<SimulationProfileService> logger)
{
    public async Task<IReadOnlyList<SimulationProfileResponse>> GetProfilesAsync(CancellationToken ct = default)
        => await dbContext.SimulationProfiles
            .AsNoTracking()
            .OrderBy(x => x.FullName)
            .Select(x => new SimulationProfileResponse(
                x.Id,
                x.FullName,
                x.Age,
                x.Occupation,
                x.FormalityLevel,
                JsonDocumentFactory.ToStringArray(x.Interests),
                x.SystemPrompt,
                x.CreatedAt))
            .ToListAsync(ct);

    public async Task<SimulationProfileResponse> CreateProfileAsync(CreateSimulationProfileRequest request, CancellationToken ct = default)
    {
        var profile = new SimulationProfile
        {
            FullName = request.FullName.Trim(),
            Age = request.Age,
            Occupation = request.Occupation.Trim(),
            FormalityLevel = request.FormalityLevel,
            Interests = JsonDocumentFactory.Create(request.Interests),
            SystemPrompt = request.SystemPrompt.Trim()
        };

        dbContext.SimulationProfiles.Add(profile);
        await dbContext.SaveChangesAsync(ct);
        logger.LogInformation("Created simulation profile {ProfileId}", profile.Id);

        return MapProfile(profile);
    }

    public async Task<SimulationProfileResponse> UpdateProfileAsync(Guid id, UpdateSimulationProfileRequest request, CancellationToken ct = default)
    {
        var profile = await dbContext.SimulationProfiles.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new ApiException("NOT_FOUND", $"Profile '{id}' was not found.", System.Net.HttpStatusCode.NotFound);

        profile.FullName = request.FullName.Trim();
        profile.Age = request.Age;
        profile.Occupation = request.Occupation.Trim();
        profile.FormalityLevel = request.FormalityLevel;
        profile.Interests = JsonDocumentFactory.Create(request.Interests);
        profile.SystemPrompt = request.SystemPrompt.Trim();

        await dbContext.SaveChangesAsync(ct);
        return MapProfile(profile);
    }

    public async Task DeleteProfileAsync(Guid id, CancellationToken ct = default)
    {
        var profile = await dbContext.SimulationProfiles
            .Include(x => x.Instances)
            .FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new ApiException("NOT_FOUND", $"Profile '{id}' was not found.", System.Net.HttpStatusCode.NotFound);

        if (profile.Instances.Count > 0)
        {
            throw new ApiException("PROFILE_IN_USE", "Profiles assigned to instances cannot be deleted.");
        }

        dbContext.SimulationProfiles.Remove(profile);
        await dbContext.SaveChangesAsync(ct);
    }

    private static SimulationProfileResponse MapProfile(SimulationProfile profile)
        => new(
            profile.Id,
            profile.FullName,
            profile.Age,
            profile.Occupation,
            profile.FormalityLevel,
            JsonDocumentFactory.ToStringArray(profile.Interests),
            profile.SystemPrompt,
            profile.CreatedAt);
}
