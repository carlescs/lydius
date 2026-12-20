using System.Text.Json.Serialization;
using Lydius.Core.Findings;

namespace Lydius.Core.Contracts;

/// <summary>Which issues a quality gate condition counts.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<QualityGateScope>))]
public enum QualityGateScope
{
    /// <summary>Non-dismissed issues introduced since the baseline analysis.</summary>
    New = 0,

    /// <summary>All non-dismissed issues reported in the analysis (new and existing).</summary>
    Open = 1,
}

/// <summary>How a quality gate condition matches finding severities.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<QualityGateSeverityMatch>))]
public enum QualityGateSeverityMatch
{
    /// <summary>Issues at or above the configured severity.</summary>
    AtOrAbove = 0,

    /// <summary>Issues with the exact configured severity only.</summary>
    Exact = 1,
}

/// <summary>Which issues a quality gate condition counts: code issues, security hotspots, dependency advisories or all.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<QualityGateCategory>))]
public enum QualityGateCategory
{
    /// <summary>Code issues, security hotspots and dependency advisories together (how conditions worked before the split).</summary>
    All = 0,

    /// <summary>Code issues: findings of the analyzer rules and secrets that are not security hotspots.</summary>
    Code = 1,

    /// <summary>Dependency advisories: vulnerable packages found by SCA.</summary>
    Advisories = 2,

    /// <summary>Security hotspots: findings of rules that mark security-sensitive code for review.</summary>
    Hotspots = 3,

    /// <summary>Code smells: findings of rules that report maintainability or design issues.</summary>
    CodeSmells = 4,
}

/// <summary>One threshold in a <see cref="QualityGatePolicy"/>.</summary>
/// <param name="Category">Which issues it counts; <see cref="QualityGateCategory.All"/> when omitted.</param>
public sealed record QualityGateCondition(
    QualityGateScope Scope,
    Severity Severity,
    QualityGateSeverityMatch Match,
    int MaxIssues,
    QualityGateCategory Category = QualityGateCategory.All);

/// <summary>Which code a coverage condition measures (ADR 0051).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CoverageScope>))]
public enum CoverageScope
{
    /// <summary>Every coverable line (or branch) of the analysis.</summary>
    Overall = 0,

    /// <summary>Coverable lines added or changed since the baseline analysis.</summary>
    New = 1,
}

/// <summary>What a coverage condition counts.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CoverageMetric>))]
public enum CoverageMetric
{
    Lines = 0,
    Branches = 1,
}

/// <summary>A minimum coverage in a <see cref="QualityGatePolicy"/>: fails when coverage is below <paramref name="MinPercent"/>.</summary>
/// <param name="MinPercent">0–100, at most one decimal.</param>
public sealed record CoverageCondition(CoverageScope Scope, CoverageMetric Metric, double MinPercent);

/// <summary>
/// Configurable quality gate: a list of conditions that must all hold for an analysis to pass.
/// An empty list always passes.
/// </summary>
/// <param name="Coverage">
/// Minimum coverage conditions (ADR 0051); null or empty for none. A condition on coverage the analysis did not measure
/// (no report, nothing coverable, no new code) passes.
/// </param>
public sealed record QualityGatePolicy(IReadOnlyList<QualityGateCondition> Conditions, IReadOnlyList<CoverageCondition>? Coverage = null)
{
    public const int MaxConditions = 50;
    public const int MinMaxIssues = 0;
    public const int MaxMaxIssues = 1_000_000;

    /// <summary>One per scope and metric.</summary>
    public const int MaxCoverageConditions = 4;

    /// <summary>The coverage conditions, never null.</summary>
    [JsonIgnore]
    public IReadOnlyList<CoverageCondition> CoverageConditions => Coverage ?? [];

    /// <summary>Default gate: no new critical or high issues.</summary>
    public static QualityGatePolicy Default { get; } = new(
    [
        new QualityGateCondition(QualityGateScope.New, Severity.High, QualityGateSeverityMatch.AtOrAbove, 0),
    ]);
}

/// <summary>Validates and normalizes <see cref="QualityGatePolicy"/> inputs.</summary>
public static class QualityGatePolicyValidator
{
    public static Dictionary<string, string[]>? Validate(QualityGatePolicy? policy, string prefix = "qualityGate")
    {
        if (policy is null || policy.Conditions is null)
        {
            return new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                [$"{prefix}.conditions"] = ["Conditions are required."],
            };
        }

        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (policy.Conditions.Count > QualityGatePolicy.MaxConditions)
        {
            errors[$"{prefix}.conditions"] = [$"At most {QualityGatePolicy.MaxConditions} conditions are allowed."];
        }

        var seen = new HashSet<(QualityGateCategory Category, QualityGateScope Scope, Severity Severity, QualityGateSeverityMatch EffectiveMatch)>();
        for (var i = 0; i < policy.Conditions.Count; i++)
        {
            ValidateCondition(policy.Conditions[i], $"{prefix}.conditions[{i}]", errors, seen);
        }

        ValidateCoverage(policy.Coverage, prefix, errors);
        return errors.Count > 0 ? errors : null;
    }

    private static void ValidateCoverage(IReadOnlyList<CoverageCondition>? conditions, string prefix, Dictionary<string, string[]> errors)
    {
        if (conditions is null)
        {
            return;
        }

        if (conditions.Count > QualityGatePolicy.MaxCoverageConditions)
        {
            errors[$"{prefix}.coverage"] = [$"At most {QualityGatePolicy.MaxCoverageConditions} coverage conditions are allowed."];
        }

        var seen = new HashSet<(CoverageScope, CoverageMetric)>();
        for (var i = 0; i < conditions.Count; i++)
        {
            var key = $"{prefix}.coverage[{i}]";
            if (conditions[i] is not { } condition)
            {
                errors[key] = ["Condition cannot be null."];
                continue;
            }

            if (!Enum.IsDefined(condition.Scope))
            {
                errors[$"{key}.scope"] = ["Invalid scope."];
            }
            else if (!Enum.IsDefined(condition.Metric))
            {
                errors[$"{key}.metric"] = ["Invalid metric."];
            }
            else if (!seen.Add((condition.Scope, condition.Metric)))
            {
                errors[key] = ["Duplicate coverage condition for the same scope and metric."];
            }

            if (!double.IsFinite(condition.MinPercent) || condition.MinPercent is < 0 or > 100)
            {
                errors[$"{key}.minPercent"] = ["Must be between 0 and 100."];
            }
        }
    }

    private static void ValidateCondition(
        QualityGateCondition? condition,
        string key,
        Dictionary<string, string[]> errors,
        HashSet<(QualityGateCategory Category, QualityGateScope Scope, Severity Severity, QualityGateSeverityMatch EffectiveMatch)> seen)
    {
        if (condition is null)
        {
            errors[key] = ["Condition cannot be null."];
            return;
        }

        var enumsValid = ValidateConditionEnums(condition, key, errors);

        if (condition.MaxIssues is < QualityGatePolicy.MinMaxIssues or > QualityGatePolicy.MaxMaxIssues)
        {
            errors[$"{key}.maxIssues"] =
                [$"Must be between {QualityGatePolicy.MinMaxIssues} and {QualityGatePolicy.MaxMaxIssues}."];
        }

        if (enumsValid && !seen.Add(GetDeduplicationKey(condition)))
        {
            errors[key] = ["Duplicate condition for the same category, scope and severity."];
        }
    }

    private static bool ValidateConditionEnums(
        QualityGateCondition condition,
        string key,
        Dictionary<string, string[]> errors)
    {
        var valid = true;

        if (!Enum.IsDefined(condition.Scope))
        {
            errors[$"{key}.scope"] = ["Invalid scope."];
            valid = false;
        }

        if (!Enum.IsDefined(condition.Category))
        {
            errors[$"{key}.category"] = ["Invalid category."];
            valid = false;
        }

        if (!Enum.IsDefined(condition.Severity))
        {
            errors[$"{key}.severity"] = ["Invalid severity."];
            valid = false;
        }

        if (!Enum.IsDefined(condition.Match))
        {
            errors[$"{key}.match"] = ["Invalid severity match."];
            valid = false;
        }

        return valid;
    }

    private static (QualityGateCategory Category, QualityGateScope Scope, Severity Severity, QualityGateSeverityMatch EffectiveMatch)
        GetDeduplicationKey(QualityGateCondition condition)
    {
        var effectiveMatch = condition.Severity == Severity.Critical
            ? QualityGateSeverityMatch.AtOrAbove
            : condition.Match;
        return (condition.Category, condition.Scope, condition.Severity, effectiveMatch);
    }

    public static QualityGatePolicy Normalize(QualityGatePolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        return new QualityGatePolicy(
            [.. policy.Conditions],
            policy.Coverage is { Count: > 0 } coverage
                ? [.. coverage.Select(c => c with { MinPercent = Math.Round(c.MinPercent, 1) })]
                : null);
    }
}
