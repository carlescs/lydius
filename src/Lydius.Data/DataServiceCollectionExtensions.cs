using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lydius.Data;

public static class DataServiceCollectionExtensions
{
    public const string ConnectionStringName = "Lydius";

    public static IServiceCollection AddLydiusData(this IServiceCollection services, string? connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString, $"ConnectionStrings:{ConnectionStringName}");
        return services.AddDbContext<LydiusDbContext>(options => options.UseNpgsql(connectionString));
    }
}
