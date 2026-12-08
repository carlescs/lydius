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
    /// <param name="policy">Effective quality gate policy (project override or global server setting).</param>
    public static (GateStatus Status, string Reason) Evaluate(bool hasBaseline, IssueCounts counts, QualityGatePolicy policy)
    {
        if (policy.Conditions.Count == 0)
        {
            return (GateStatus.Passed, "No quality gate conditions configured.");
        }

        var evaluatedConditions = hasBaseline
            ? policy.Conditions
            : [.. policy.Conditions.Where(c => c.Scope == QualityGateScope.Open)];

        if (!hasBaseline && evaluatedConditions.Count == 0)
        {
            return (GateStatus.Passed, "First analysis: baseline established, no issues are new.");
        }

        var failures = new List<(QualityGateCondition Condition, int Actual)>();
        foreach (var condition in evaluatedConditions)
        {
            var actual = counts.Count(condition);
            if (actual > condition.MaxIssues)
            {
                failures.Add((condition, actual));
            }
        }

        if (failures.Count > 0)
        {
            return (GateStatus.Failed, FormatFailures(failures));
        }

        return !hasBaseline
            ? (GateStatus.Passed, "First analysis: baseline established, all open-issue conditions passed.")
            : (GateStatus.Passed, FormatPass(policy.Conditions));
    }

    private static string FormatFailures(List<(QualityGateCondition Condition, int Actual)> failures)
    {
        if (failures.Count == 1)
        {
            return Truncate(FormatFailureClause(failures[0].Condition, failures[0].Actual) + ".");
        }

        return Truncate(string.Join("; ", failures.Select(f => FormatFailureClause(f.Condition, f.Actual))) + ".");
    }

    private static string FormatFailureClause(QualityGateCondition condition, int actual)
    {
        var scope = ScopeLabel(condition.Scope);
        var severity = SeverityLabel(condition.Severity, condition.Match);
        return condition.MaxIssues == 0
            ? string.Create(CultureInfo.InvariantCulture, $"{actual} {scope} {severity} issue(s)")
            : string.Create(CultureInfo.InvariantCulture, $"{actual} {scope} {severity} issue(s) (max {condition.MaxIssues})");
    }

    private static string FormatPass(IReadOnlyList<QualityGateCondition> conditions)
    {
        if (conditions.Count == 1)
        {
            var condition = conditions[0];
            var scope = ScopeLabel(condition.Scope);
            var severity = SeverityLabel(condition.Severity, condition.Match);
            return condition.MaxIssues == 0
                ? $"No {scope} {severity} issues."
                : string.Create(CultureInfo.InvariantCulture, $"Within limit: max {condition.MaxIssues} {scope} {severity} issue(s).");
        }

        return string.Create(CultureInfo.InvariantCulture, $"All {conditions.Count} quality gate conditions passed.");
    }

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
