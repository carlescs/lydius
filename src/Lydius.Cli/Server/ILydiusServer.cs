using Lydius.Analyzers.Sca;
using Lydius.Core.Contracts;

namespace Lydius.Cli.Server;

/// <summary>What the CLI needs from a Lydius server.</summary>
internal interface ILydiusServer : IAdvisorySource
{
    Task<AnalysisUploadResponse> UploadAnalysisAsync(AnalysisUploadRequest analysis, CancellationToken ct);
}
