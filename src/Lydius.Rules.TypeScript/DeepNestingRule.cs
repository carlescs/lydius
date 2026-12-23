using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>if</c>, loops, <c>switch</c> and <c>try</c> nested deeper than the maximum.
/// </summary>
[LydiusRule(
    "typescript/deep-nesting",
    FindingKind.Sast,
    "Control flow nested too deeply",
    Severity.Low,
    "if, loops, switch and try nested deeper than the maximum.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-134",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum depth", "The deepest nesting a function may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 20)]
public sealed class DeepNestingRule(RuleParameters? parameters = null) : TypeScriptNodeRule("if_statement", "for_statement", "for_in_statement", "while_statement", "do_statement", "switch_statement", "try_statement")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 4;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent?.Kind != "else_clause" && node.Ancestors().TakeWhile(a => !Calls.IsFunction(a)).Count(a => a.Kind is "for_statement" or "for_in_statement" or "while_statement" or "do_statement" or "switch_statement" or "try_statement" || a.Kind == "if_statement" && a.Parent?.Kind != "else_clause") == maximum
            ? At(node, $"This is nested more than {maximum} deep. Return early, or move the inner part to a function.")
            : null;
}
