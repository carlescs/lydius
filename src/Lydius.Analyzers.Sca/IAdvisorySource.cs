using Lydius.Core.Contracts;

namespace Lydius.Analyzers.Sca;

/// <summary>Looks up advisories for package versions. The CLI implements it by asking the Lydius API.</summary>
public interface IAdvisorySource
{
    Task<IReadOnlyList<AdvisoryMatch>> QueryAsync(IReadOnlyList<PackageVersion> packages, CancellationToken ct);
}
