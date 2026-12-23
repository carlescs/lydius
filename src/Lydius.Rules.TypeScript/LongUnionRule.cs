using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Inline unions with more types than the maximum (type aliases are left out).
/// </summary>
[LydiusRule(
    "typescript/long-union",
    FindingKind.Sast,
    "Union with many types",
    Severity.Info,
    "Inline unions with more types than the maximum (type aliases are left out).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4622",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum types", "The highest number of types an inline union may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 100)]
public sealed class LongUnionRule(RuleParameters? parameters = null) : TypeScriptNodeRule("union_type")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 3;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent?.Kind is not ("union_type" or "type_alias_declaration") && Count(node) is var count && count > maximum ? At(node, $"This joins {count} types. Give the union a name.") : null;

    private static int Count(TsNode node) => node.Kind == "union_type" ? node.NamedChildren.Sum(Count) : 1;
}
