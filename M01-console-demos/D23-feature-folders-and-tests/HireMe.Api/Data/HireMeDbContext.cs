using Microsoft.EntityFrameworkCore;

namespace HireMe.Api.Data;

public class HireMeDbContext(DbContextOptions<HireMeDbContext> options)
    : DbContext(options)
{
    public DbSet<Mission> Missions => Set<Mission>();
    public DbSet<Proposal> Proposals => Set<Proposal>();
    public DbSet<Freelancer> Freelancers => Set<Freelancer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Mission>(mission =>
        {
            mission.Property(m => m.Title).HasMaxLength(200);
            mission.Property(m => m.Budget).HasColumnType("decimal(18,2)");
            mission.Property(m => m.Status).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<Freelancer>(freelancer =>
        {
            freelancer.Property(f => f.DisplayName).HasMaxLength(100);
            freelancer.Property(f => f.Email).HasMaxLength(256);
        });

        modelBuilder.Entity<Proposal>(proposal =>
        {
            proposal.Property(p => p.ProposedRate).HasColumnType("decimal(18,2)");
            proposal.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
            proposal.HasOne<Mission>().WithMany().HasForeignKey(p => p.MissionId);
            proposal.HasOne(p => p.Freelancer).WithMany().HasForeignKey(p => p.FreelancerId);

            // The schema itself allows at most one accepted proposal per mission.
            proposal.HasIndex(p => p.MissionId)
                .IsUnique()
                .HasFilter("[Status] = 'Accepted'");
        });
    }
}
