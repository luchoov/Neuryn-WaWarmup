using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using WarmupPlatform.Shared;

namespace WarmupPlatform.InstanceManager;

public sealed class WarmupPlatformDbContext(DbContextOptions<WarmupPlatformDbContext> options) : DbContext(options)
{
    public DbSet<Instance> Instances => Set<Instance>();
    public DbSet<SimulationProfile> SimulationProfiles => Set<SimulationProfile>();
    public DbSet<ConversationSession> ConversationSessions => Set<ConversationSession>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<PublicEntity> PublicEntities => Set<PublicEntity>();
    public DbSet<WarmupLog> WarmupLogs => Set<WarmupLog>();
    public DbSet<OrchestratorConfig> OrchestratorConfigs => Set<OrchestratorConfig>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Instance>(entity =>
        {
            entity.ToTable("instances");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.PhoneNumber).IsUnique();
            entity.Property(x => x.PhoneNumber).HasMaxLength(32).IsRequired();
            entity.Property(x => x.Role).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.Phase).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.DailyTxCount).HasDefaultValue(0);
            entity.Property(x => x.LastDailyReset).IsRequired();
            entity.Property(x => x.CreatedAt).IsRequired();
            entity.Property(x => x.UpdatedAt).IsRequired();
            entity.HasOne(x => x.Profile)
                .WithMany(x => x.Instances)
                .HasForeignKey(x => x.ProfileId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SimulationProfile>(entity =>
        {
            entity.ToTable("simulation_profiles");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.FullName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Age).IsRequired();
            entity.Property(x => x.Occupation).HasMaxLength(160).IsRequired();
            entity.Property(x => x.FormalityLevel).IsRequired();
            entity.Property(x => x.Interests).HasColumnType("jsonb").IsRequired();
            entity.Property(x => x.SystemPrompt).HasColumnType("text").IsRequired();
            entity.Property(x => x.CreatedAt).IsRequired();
        });

        modelBuilder.Entity<ConversationSession>(entity =>
        {
            entity.ToTable("conversation_sessions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.FlowType).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.TurnCount).HasDefaultValue(0);
            entity.Property(x => x.OpenedAt).IsRequired();
            entity.HasOne(x => x.InstanceA)
                .WithMany(x => x.SessionsAsPrimary)
                .HasForeignKey(x => x.InstanceAId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.InstanceB)
                .WithMany(x => x.SessionsAsSupport)
                .HasForeignKey(x => x.InstanceBId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Message>(entity =>
        {
            entity.ToTable("messages");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Content).HasColumnType("text").IsRequired();
            entity.Property(x => x.SentAt).IsRequired();
            entity.HasOne(x => x.Session)
                .WithMany(x => x.Messages)
                .HasForeignKey(x => x.SessionId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Sender)
                .WithMany(x => x.Messages)
                .HasForeignKey(x => x.SenderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PublicEntity>(entity =>
        {
            entity.ToTable("public_entities");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.PhoneNumber).IsUnique();
            entity.Property(x => x.PhoneNumber).HasMaxLength(32).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(160).IsRequired();
            entity.Property(x => x.TriggerKeyword).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Category).HasMaxLength(120).IsRequired();
        });

        modelBuilder.Entity<WarmupLog>(entity =>
        {
            entity.ToTable("warmup_logs");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.EventType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Detail).HasColumnType("jsonb").IsRequired();
            entity.Property(x => x.OccurredAt).IsRequired();
            entity.HasOne(x => x.Instance)
                .WithMany(x => x.Logs)
                .HasForeignKey(x => x.InstanceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrchestratorConfig>(entity =>
        {
            entity.ToTable("orchestrator_configs");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Timezone).HasMaxLength(120).IsRequired();
            entity.Property(x => x.UpdatedAt).IsRequired();
        });
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;

        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.State != EntityState.Added && entry.State != EntityState.Modified)
            {
                continue;
            }

            switch (entry.Entity)
            {
                case Instance instance:
                    if (entry.State == EntityState.Added && instance.Id == Guid.Empty)
                    {
                        instance.Id = Guid.CreateVersion7();
                    }

                    if (entry.State == EntityState.Added && instance.CreatedAt == default)
                    {
                        instance.CreatedAt = now;
                    }

                    instance.UpdatedAt = now;
                    break;
                case SimulationProfile profile:
                    if (entry.State == EntityState.Added)
                    {
                        if (profile.Id == Guid.Empty)
                        {
                            profile.Id = Guid.CreateVersion7();
                        }

                        if (profile.CreatedAt == default)
                        {
                            profile.CreatedAt = now;
                        }
                    }
                    break;
                case ConversationSession session:
                    if (entry.State == EntityState.Added)
                    {
                        if (session.Id == Guid.Empty)
                        {
                            session.Id = Guid.CreateVersion7();
                        }

                        if (session.OpenedAt == default)
                        {
                            session.OpenedAt = now;
                        }
                    }
                    break;
                case Message message:
                    if (entry.State == EntityState.Added)
                    {
                        if (message.Id == Guid.Empty)
                        {
                            message.Id = Guid.CreateVersion7();
                        }

                        if (message.SentAt == default)
                        {
                            message.SentAt = now;
                        }
                    }
                    break;
                case PublicEntity publicEntity:
                    if (entry.State == EntityState.Added && publicEntity.Id == Guid.Empty)
                    {
                        publicEntity.Id = Guid.CreateVersion7();
                    }
                    break;
                case WarmupLog log:
                    if (entry.State == EntityState.Added)
                    {
                        if (log.Id == Guid.Empty)
                        {
                            log.Id = Guid.CreateVersion7();
                        }

                        if (log.OccurredAt == default)
                        {
                            log.OccurredAt = now;
                        }
                    }
                    break;
                case OrchestratorConfig config:
                    if (entry.State == EntityState.Added && config.Id == Guid.Empty)
                    {
                        config.Id = Guid.CreateVersion7();
                    }

                    config.UpdatedAt = now;
                    break;
            }
        }

        return await base.SaveChangesAsync(cancellationToken);
    }
}

public sealed class WarmupPlatformDbContextFactory : IDesignTimeDbContextFactory<WarmupPlatformDbContext>
{
    public WarmupPlatformDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<WarmupPlatformDbContext>();
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? "Host=localhost;Database=warmup_platform;Username=warmup;Password=warmup_dev";

        optionsBuilder.UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly("WarmupPlatform.Api"));
        return new WarmupPlatformDbContext(optionsBuilder.Options);
    }
}
