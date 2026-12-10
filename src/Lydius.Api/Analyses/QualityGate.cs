using System.Globalization;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;

namespace Lydius.Api.Analyses;

/// <summary>Evaluates an analysis's issue counts against a <see cref="QualityGatePolicy"/>.</summary>
internal static class QualityGate
{
    private const int MaxReasonLength = 500;

    /// <param name="hasBaseline">False on the first analysis of a project: everything found is the baseline.</param>
    /// <param name="counts">Non-dismissed issue counts by scope and severity.</param>
    /// <param name="coverage">The analysis's coverage; null when it uploaded none (ADR 0051).</param>
    /// <param name="policy">Effective quality gate policy (project override or global server setting).</param>
    public static (GateStatus Status, string Reason) Evaluate(
        bool hasBaseline, IssueCounts counts, CoverageTotals? coverage, QualityGatePolicy policy)
    {
        if (policy.Conditions.Count == 0 && policy.CoverageConditions.Count == 0)
        {
            return (GateStatus.Passed, "No quality gate conditions configured.");
        }

        var evaluatedConditions = hasBaseline
            ? policy.Conditions
            : [.. policy.Conditions.Where(c => c.Scope == QualityGateScope.Open)];

        var failures = new List<string>();
        foreach (var condition in evaluatedConditions)
        {
            var actual = counts.Count(condition);
            if (actual > condition.MaxIssues)
            {
                failures.Add(FormatFailureClause(condition, actual));
            }
        }

        var measured = CheckCoverage(coverage, policy.CoverageConditions, failures);
        if (failures.Count > 0)
        {
            return (GateStatus.Failed, Truncate(string.Join("; ", failures) + "."));
        }

        if (policy.CoverageConditions.Count > 0)
        {
            return (GateStatus.Passed, FormatCoveragePass(evaluatedConditions.Count, measured, policy.CoverageConditions.Count, coverage));
        }

        if (hasBaseline)
        {
            return (GateStatus.Passed, FormatPass(policy.Conditions));
        }

        return evaluatedConditions.Count == 0
            ? (GateStatus.Passed, "First analysis: baseline established, no issues are new.")
            : (GateStatus.Passed, "First analysis: baseline established, all open-issue conditions passed.");
    }

    /// <summary>
    /// Adds a failure for each coverage condition below its minimum; returns how many were measured. Coverage that was
    /// not measured (no report, nothing coverable, no new code or no baseline) does not fail.
    /// </summary>
    private static int CheckCoverage(CoverageTotals? coverage, IReadOnlyList<CoverageCondition> conditions, List<string> failures)
    {
        var measured = 0;
        foreach (var condition in conditions)
        {
            if (Measure(coverage, condition) is not { } percent)
            {
                continue;
            }

            measured++;
            if (percent < condition.MinPercent)
            {
                failures.Add(string.Create(
                    CultureInfo.InvariantCulture,
                    $"{CoverageLabel(condition)} {CoverageTotals.Format(percent)} (min {CoverageTotals.Format(condition.MinPercent)})"));
            }
        }

        return measured;
    }

    private static string FormatCoveragePass(int issueConditions, int measured, int coverageConditions, CoverageTotals? coverage)
    {
        var passed = issueConditions + measured;
        var reason = passed == 0
            ? "No quality gate condition applied."
            : string.Create(CultureInfo.InvariantCulture, $"All {passed} quality gate condition(s) passed.");
        var unmeasured = coverageConditions - measured;
        if (unmeasured == 0)
        {
            return reason;
        }

        return Truncate(reason + (coverage is null
            ? " Coverage not measured: no coverage report."
            : string.Create(CultureInfo.InvariantCulture, $" {unmeasured} coverage condition(s) had nothing to measure.")));
    }

    /// <summary>The coverage a condition looks at, in percent; null when there is none to measure.</summary>
    internal static double? Measure(CoverageTotals? coverage, CoverageCondition condition) => coverage is null
        ? null
        : (condition.Scope, condition.Metric) switch
        {
            (CoverageScope.Overall, CoverageMetric.Lines) => coverage.LinePercent,
            (CoverageScope.Overall, CoverageMetric.Branches) => coverage.BranchPercent,
            (CoverageScope.New, CoverageMetric.Lines) => coverage.NewLinePercent,
            (CoverageScope.New, CoverageMetric.Branches) => coverage.NewBranchPercent,
            _ => null,
        };

    private static string CoverageLabel(CoverageCondition condition) =>
        (condition.Scope == CoverageScope.New ? "new-code " : string.Empty)
        + (condition.Metric == CoverageMetric.Branches ? "branch" : "line") + " coverage";

    private static string FormatFailureClause(QualityGateCondition condition, int actual)
    {
        var scope = ScopeLabel(condition.Scope);
        var severity = SeverityLabel(condition.Severity, condition.Match);
        return condition.MaxIssues == 0
            ? string.Create(CultureInfo.InvariantCulture, $"{actual} {scope} {severity} {Noun(condition.Category)}")
            : string.Create(CultureInfo.InvariantCulture, $"{actual} {scope} {severity} {Noun(condition.Category)} (max {condition.MaxIssues})");
    }

    private static string FormatPass(IReadOnlyList<QualityGateCondition> conditions)
    {
        if (conditions.Count == 1)
        {
            var condition = conditions[0];
            var scope = ScopeLabel(condition.Scope);
            var severity = SeverityLabel(condition.Severity, condition.Match);
            var plural = condition.Category == QualityGateCategory.Advisories ? "dependency advisories" : "issues";
            var noun = condition.Category == QualityGateCategory.Code ? "code issues" : plural;
            return condition.MaxIssues == 0
                ? $"No {scope} {severity} {noun}."
                : string.Create(CultureInfo.InvariantCulture, $"Within limit: max {condition.MaxIssues} {scope} {severity} {Noun(condition.Category)}.");
        }

        return string.Create(CultureInfo.InvariantCulture, $"All {conditions.Count} quality gate conditions passed.");
    }

    /// <summary>What a condition counts, for the gate's reason (ADR 0057).</summary>
    private static string Noun(QualityGateCategory category) => category switch
    {
        QualityGateCategory.Code => "code issue(s)",
        QualityGateCategory.Advisories => "dependency advisory(ies)",
        _ => "issue(s)",
    };

    private static string ScopeLabel(QualityGateScope scope) => scope switch
    {
        QualityGateScope.New => "new",
        QualityGateScope.Open => "open",
        _ => "open",
    };

    private static string SeverityLabel(Severity severity, QualityGateSeverityMatch match) => match switch
    {
        QualityGateSeverityMatch.Exact => severity.ToString().ToLowerInvariant(),
        QualityGateSeverityMatch.AtOrAbove => severity switch
        {
            Severity.Critical => "critical",
            Severity.High => "critical or high",
            Severity.Medium => "medium or higher",
            Severity.Low => "low or higher",
            Severity.Info => "info or higher",
            _ => severity.ToString().ToLowerInvariant(),
        },
        _ => severity.ToString().ToLowerInvariant(),
    };

    private static string Truncate(string reason) =>
        reason.Length <= MaxReasonLength ? reason : reason[..(MaxReasonLength - 1)] + "…";
}
