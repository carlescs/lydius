using Lydius.Analyzers.Sca;
using Lydius.Core.Contracts;

namespace Lydius.Cli.Server;

/// <summary>What the CLI needs from a Lydius server.</summary>
internal interface ILydiusServer : IAdvisorySource
{
    /// <summary>Catalog ids of the rules the token's project turned off; none when the server predates rule selection.</summary>
    Task<IReadOnlyList<string>> GetDisabledRulesAsync(CancellationToken ct);

    Task<AnalysisUploadResponse> UploadAnalysisAsync(AnalysisUploadRequest analysis, CancellationToken ct);
}
