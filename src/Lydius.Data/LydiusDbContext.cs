using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Data;

public sealed class LydiusDbContext(DbContextOptions<LydiusDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();

    public DbSet<Advisory> Advisories => Set<Advisory>();

    public DbSet<AdvisoryPackage> AdvisoryPackages => Set<AdvisoryPackage>();

    public DbSet<AdvisorySyncState> AdvisorySyncStates => Set<AdvisorySyncState>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Project>(project =>
        {
            project.ToTable("projects");
            project.HasKey(p => p.Id);
            project.Property(p => p.Name).HasMaxLength(200);
            project.Property(p => p.RepoUrl).HasMaxLength(2000);
            project.HasIndex(p => p.Name).IsUnique();
        });

        modelBuilder.Entity<Advisory>(advisory =>
        {
            advisory.ToTable("advisories");
            advisory.HasKey(a => a.Id);
            advisory.Property(a => a.Id).HasMaxLength(100);
            advisory.Property(a => a.Severity).HasConversion<string>().HasMaxLength(20);
            advisory.HasMany(a => a.Packages)
                .WithOne(p => p.Advisory)
                .HasForeignKey(p => p.AdvisoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AdvisoryPackage>(package =>
        {
            package.ToTable("advisory_packages");
            package.HasKey(p => p.Id);
            package.Property(p => p.Ecosystem).HasConversion<string>().HasMaxLength(20);
            package.Property(p => p.Name).HasMaxLength(300);
            package.Property(p => p.AffectedJson).HasColumnType("jsonb");
            package.HasIndex(p => new { p.Ecosystem, p.Name });
        });

        modelBuilder.Entity<AdvisorySyncState>(state =>
        {
            state.ToTable("advisory_sync_states");
            state.HasKey(s => s.Ecosystem);
            state.Property(s => s.Ecosystem).HasConversion<string>().HasMaxLength(20);
        });
    }
}
