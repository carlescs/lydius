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

/// <summary>One threshold in a <see cref="QualityGatePolicy"/>.</summary>
public sealed record QualityGateCondition(
    QualityGateScope Scope,
    Severity Severity,
    QualityGateSeverityMatch Match,
    int MaxIssues);

/// <summary>
/// Configurable quality gate: a list of conditions that must all hold for an analysis to pass.
/// An empty list always passes.
/// </summary>
public sealed record QualityGatePolicy(IReadOnlyList<QualityGateCondition> Conditions)
{
    public const int MaxConditions = 50;
    public const int MinMaxIssues = 0;
    public const int MaxMaxIssues = 1_000_000;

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

        var seen = new HashSet<(QualityGateScope Scope, Severity Severity, QualityGateSeverityMatch EffectiveMatch)>();
        for (var i = 0; i < policy.Conditions.Count; i++)
        {
            ValidateCondition(policy.Conditions[i], $"{prefix}.conditions[{i}]", errors, seen);
        }

        return errors.Count > 0 ? errors : null;
    }

    private static void ValidateCondition(
        QualityGateCondition? condition,
        string key,
        Dictionary<string, string[]> errors,
        HashSet<(QualityGateScope Scope, Severity Severity, QualityGateSeverityMatch EffectiveMatch)> seen)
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
            errors[key] = ["Duplicate condition for the same scope and severity."];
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

    private static (QualityGateScope Scope, Severity Severity, QualityGateSeverityMatch EffectiveMatch)
        GetDeduplicationKey(QualityGateCondition condition)
    {
        var effectiveMatch = condition.Severity == Severity.Critical
            ? QualityGateSeverityMatch.AtOrAbove
            : condition.Match;
        return (condition.Scope, condition.Severity, effectiveMatch);
    }

    public static QualityGatePolicy Normalize(QualityGatePolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        return new QualityGatePolicy([.. policy.Conditions]);
    }
}
