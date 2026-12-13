using Lydius.Analyzers.TypeScript.Metrics;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Classes and interfaces whose efferent coupling (distinct imported or referenced types) exceeds the project's
/// maximum (<c>max</c>, 25 by default): they depend on too many collaborators and are harder to change and test.
/// </summary>
[LydiusRule(
    RuleId,
    FindingKind.Sast,
    "High efferent coupling",
    Severity.Low,
    "Classes and interfaces that depend on too many other types (efferent coupling above the maximum) are harder to change and test.",
    HelpUri = "https://en.wikipedia.org/wiki/Coupling_(computer_programming)",
    Group = "Architecture")]
[RuleParameter(
    MaximumParameter,
    RuleParameterType.Integer,
    "Maximum efferent coupling",
    "The highest number of distinct types a class or interface may depend on without being reported.",
    Default = DefaultMaximum,
    Minimum = 1,
    Maximum = 1000)]
public sealed class HighCouplingRule(int maximum = HighCouplingRule.DefaultMaximum) : ITypeScriptRule
{
    public const string RuleId = "typescript/high-coupling";
    public const string MaximumParameter = "max";
    public const int DefaultMaximum = 25;

    public int Maximum { get; } = maximum >= 1 ? maximum : throw new ArgumentOutOfRangeException(nameof(maximum));

    public HighCouplingRule(RuleParameters parameters)
        : this((parameters ?? throw new ArgumentNullException(nameof(parameters))).GetInt32(MaximumParameter, DefaultMaximum))
    {
    }

    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        foreach (var node in tree.Root.Descendants())
        {
            ct.ThrowIfCancellationRequested();
            if (node.Kind is not ("class_declaration" or "abstract_class_declaration" or "interface_declaration"))
            {
                continue;
            }

            var nameNode = node.Field("name");
            if (nameNode is null)
            {
                continue;
            }

            var result = TsTypeMetrics.Analyze(node, tree, ct);
            if (result.EfferentCoupling > Maximum)
            {
                yield return new TsRuleMatch(
                    nameNode,
                    $"'{nameNode.Text}' has an efferent coupling (Ce) of {result.EfferentCoupling}, above the maximum of {Maximum}. Split responsibilities or depend on fewer abstractions.",
                    SnippetNode: node);
            }
        }
    }
}
