using Lydius.Core.Findings;

namespace Lydius.Core.Contracts;

/// <summary>
/// An issue condition of the quality gate that an analysis failed, kept with the analysis so the dashboard can list
/// the issues that failed it (its blocking issues; ADR 0070) even after the gate is changed.
/// </summary>
/// <param name="Scope">New issues only, or every open issue.</param>
/// <param name="Severities">The severities the condition counted, its <see cref="QualityGateSeverityMatch"/> resolved.</param>
/// <param name="Category">Code issues, security hotspots, dependency advisories or all.</param>
/// <param name="Count">How many issues it counted.</param>
/// <param name="MaxIssues">How many it allowed.</param>
public sealed record GateFailure(
    QualityGateScope Scope,
    IReadOnlyList<Severity> Severities,
    QualityGateCategory Category,
    int Count,
    int MaxIssues)
{
    /// <summary>The failure of <paramref name="condition"/>, which counted <paramref name="count"/> issues.</summary>
    public static GateFailure Of(QualityGateCondition condition, int count) => new(
        condition.Scope,
        condition.Match == QualityGateSeverityMatch.Exact
            ? [condition.Severity]
            : [.. Enum.GetValues<Severity>().Where(s => s >= condition.Severity).OrderDescending()],
        condition.Category,
        count,
        condition.MaxIssues);
}
