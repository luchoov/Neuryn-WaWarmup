using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WarmupPlatform.InstanceManager;
using WarmupPlatform.Shared;

namespace WarmupPlatform.Api.Services;

public sealed class DevelopmentSeedService(
    WarmupPlatformDbContext dbContext,
    IOptions<AdminOptions> adminOptionsAccessor,
    ILogger<DevelopmentSeedService> logger)
{
    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (!await dbContext.OrchestratorConfigs.AnyAsync(ct))
        {
            dbContext.OrchestratorConfigs.Add(new OrchestratorConfig());
        }

        if (!await dbContext.SimulationProfiles.AnyAsync(ct))
        {
            var profiles = new[]
            {
                new SimulationProfile
                {
                    FullName = "Marina Quiroga",
                    Age = 29,
                    Occupation = "Analista de datos",
                    FormalityLevel = 4,
                    Interests = JsonDocumentFactory.Create(new[] { "cafe", "running", "automatizacion" }),
                    SystemPrompt = "Sos Marina. Hablas en espanol rioplatense, con tono amable, preciso y natural."
                },
                new SimulationProfile
                {
                    FullName = "Tomas Bianchi",
                    Age = 33,
                    Occupation = "Soporte tecnico",
                    FormalityLevel = 2,
                    Interests = JsonDocumentFactory.Create(new[] { "futbol", "peliculas", "tecnologia" }),
                    SystemPrompt = "Sos Tomas. Hablas relajado, breve y humano."
                }
            };

            dbContext.SimulationProfiles.AddRange(profiles);
        }

        if (!await dbContext.PublicEntities.AnyAsync(ct))
        {
            dbContext.PublicEntities.AddRange(
                new PublicEntity
                {
                    PhoneNumber = "5493511111111",
                    Name = "Hotel Cordoba Centro",
                    TriggerKeyword = "info",
                    Category = "hotel"
                },
                new PublicEntity
                {
                    PhoneNumber = "5493512222222",
                    Name = "Clinica Privada Norte",
                    TriggerKeyword = "turnos",
                    Category = "salud"
                });
        }

        await dbContext.SaveChangesAsync(ct);

        if (!await dbContext.Instances.AnyAsync(ct))
        {
            var profiles = await dbContext.SimulationProfiles.OrderBy(x => x.FullName).ToListAsync(ct);
            var primaryProfile = profiles[0];
            var supportProfile = profiles[^1];

            dbContext.Instances.AddRange(
                new Instance
                {
                    PhoneNumber = "5493515550001",
                    Role = InstanceRole.Primary,
                    Status = InstanceStatus.Warming,
                    Phase = WarmupPhase.Phase1,
                    ProfileId = primaryProfile.Id
                },
                new Instance
                {
                    PhoneNumber = "5493515550002",
                    Role = InstanceRole.Support,
                    Status = InstanceStatus.Idle,
                    Phase = WarmupPhase.Phase1,
                    ProfileId = supportProfile.Id
                });

            await dbContext.SaveChangesAsync(ct);
        }

        var admin = adminOptionsAccessor.Value;
        logger.LogInformation("Development seed completed. Admin login configured for user {Username}.", admin.Username);
    }
}
