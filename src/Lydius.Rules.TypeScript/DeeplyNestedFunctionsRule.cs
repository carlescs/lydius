using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Functions inside more functions than the maximum (test suites are left out).
/// </summary>
[LydiusRule(
    "typescript/deeply-nested-functions",
    FindingKind.Sast,
    "Functions nested too deeply",
    Severity.Low,
    "Functions inside more functions than the maximum (test suites are left out).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2004",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum depth", "The deepest nesting of functions allowed without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 20)]
public sealed class DeeplyNestedFunctionsRule(RuleParameters? parameters = null) : TypeScriptNodeRule("function_declaration", "function_expression", "arrow_function")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 4;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override TsRuleMatch? Check(TsNode node) =>
        node.Ancestors().Count(Calls.IsFunction) == maximum && !Ts.IsInTest(node) ? At(node, $"This is inside {maximum} other functions. Move it out and pass what it needs.") : null;
}
