using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Data;

public sealed class LydiusDbContext(DbContextOptions<LydiusDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();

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
    }
}
