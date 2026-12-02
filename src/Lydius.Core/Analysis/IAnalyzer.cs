using Lydius.Core.Findings;

namespace Lydius.Core.Analysis;

/// <summary>Contract every analyzer (SCA, secrets, SAST) implements.</summary>
public interface IAnalyzer
{
    /// <summary>Short stable id, e.g. "sca", "secrets", "csharp".</summary>
    string Id { get; }

    Task<IReadOnlyList<Finding>> AnalyzeAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct);
}
