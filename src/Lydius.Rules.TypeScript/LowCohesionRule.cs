using Lydius.Analyzers.TypeScript.Metrics;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Classes whose LCOM4 (Lack of Cohesion of Methods, version 4) exceeds the project's maximum (<c>max</c>, 1 by
/// default): they likely mix unrelated responsibilities. LCOM4 puts two methods (getters and setters included) in the
/// same group when they use a common field through <c>this</c> (constructor parameter properties count as fields), or
/// one calls the other, and counts the groups: 1 means one cohesive whole, 2 or more means separate groups that could
/// be separate classes. The constructor is left out; a class without methods or fields scores 0 and is never reported.
/// Off by default: the server or a project turns it on (ADR 0069).
/// </summary>
[LydiusRule(
    RuleId,
    FindingKind.Sast,
    "Low cohesion (LCOM4)",
    Severity.Low,
    "Classes whose methods split into groups that share no field and never call each other: LCOM4 (the number of groups) above the project's maximum (1 unless the project sets another). Each group is a candidate for its own class.",
    HelpUri = "https://en.wikipedia.org/wiki/Cohesion_(computer_science)",
    Group = "Architecture",
    EnabledByDefault = false)]
[RuleParameter(
    MaximumParameter,
    RuleParameterType.Integer,
    "Maximum LCOM4",
    "The highest LCOM4 (connected method-field components) a class may have without being reported.",
    Default = DefaultMaximum,
    Minimum = 1,
    Maximum = 100)]
public sealed class LowCohesionRule(int maximum = LowCohesionRule.DefaultMaximum) : ITypeScriptRule
{
    public const string RuleId = "typescript/low-cohesion";
    public const string MaximumParameter = "max";
    public const int DefaultMaximum = 1;

    public int Maximum { get; } = maximum >= 1 ? maximum : throw new ArgumentOutOfRangeException(nameof(maximum));

    public LowCohesionRule(RuleParameters parameters)
        : this((parameters ?? throw new ArgumentNullException(nameof(parameters))).GetInt32(MaximumParameter, DefaultMaximum))
    {
    }

    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        foreach (var node in tree.Root.Descendants())
        {
            ct.ThrowIfCancellationRequested();
            if (node.Kind is not ("class_declaration" or "abstract_class_declaration"))
            {
                continue;
            }

            var nameNode = node.Field("name");
            if (nameNode is null)
            {
                continue;
            }

            var result = TsTypeMetrics.Analyze(node, tree, ct);
            if (result.Lcom4 > Maximum)
            {
                yield return new TsRuleMatch(
                    nameNode,
                    $"'{nameNode.Text}' has an LCOM4 cohesion score of {result.Lcom4} ({result.MethodCount} methods, {result.FieldCount} fields), above the maximum of {Maximum}. Consider splitting into focused classes.",
                    SnippetNode: node);
            }
        }
    }
}
