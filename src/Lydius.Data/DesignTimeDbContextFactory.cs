using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Lydius.Data;

/// <summary>Lets `dotnet ef` create the context without starting the API.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<LydiusDbContext>
{
    public LydiusDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Lydius")
            ?? "Host=localhost;Port=5432;Database=lydius;Username=lydius;Password=lydius";

        var options = new DbContextOptionsBuilder<LydiusDbContext>().UseNpgsql(connectionString).Options;
        return new LydiusDbContext(options);
    }
}
