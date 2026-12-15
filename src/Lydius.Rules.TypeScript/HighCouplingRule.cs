using Lydius.Analyzers.TypeScript.Metrics;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Classes and interfaces whose efferent coupling (Ce) exceeds the project's maximum (<c>max</c>, 25 by default): they
/// depend on too many collaborators and are harder to change and test. Without type information, Ce counts the distinct
/// imported names the declaration uses (types, but also functions, constants and decorators such as <c>inject</c> or
/// <c>Component</c>), the other type names it mentions (local and global types such as <c>HTMLElement</c>) and the
/// classes it constructs with <c>new</c>; common built-ins (<c>Promise</c>, <c>Map</c>, <c>Partial</c>, ...), type
/// parameters and the type itself are left out.
/// Off by default: the server or a project turns it on (ADR 0069).
/// </summary>
[LydiusRule(
    RuleId,
    FindingKind.Sast,
    "High efferent coupling",
    Severity.Low,
    "Classes and interfaces that use too many distinct imports and types: efferent coupling (Ce) above the project's maximum (25 unless the project sets another). Imported functions and decorators count too.",
    HelpUri = "https://en.wikipedia.org/wiki/Coupling_(computer_programming)",
    Group = "Architecture",
    EnabledByDefault = false)]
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
                    $"'{nameNode.Text}' has an efferent coupling (Ce) of {result.EfferentCoupling}, above the maximum of {Maximum}. Split it into smaller types, or put related collaborators behind one type.",
                    SnippetNode: node);
            }
        }
    }
}
