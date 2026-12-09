namespace Lydius.Core.Contracts;

/// <summary>
/// Response of <c>GET /api/project/baseline?branch=…&amp;targetBranch=…</c>: the analysis an upload of that branch (or merge
/// request into the target branch) would be compared with now. The CLI diffs against its commit to tell which lines are new,
/// for coverage on new code (ADR 0051). The endpoint answers 204 when there is none (the project's first analysis).
/// </summary>
public sealed record ProjectBaselineResponse(Guid AnalysisId, string Branch, string CommitSha);
