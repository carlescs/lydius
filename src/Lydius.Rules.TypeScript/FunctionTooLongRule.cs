using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Functions with more lines than the maximum (React components and test suites are left out).
/// </summary>
[LydiusRule(
    "typescript/function-too-long",
    FindingKind.Sast,
    "Function too long",
    Severity.Low,
    "Functions with more lines than the maximum (React components and test suites are left out).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-138",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum lines", "The highest number of lines a function may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 10000)]
public sealed class FunctionTooLongRule(RuleParameters? parameters = null) : TypeScriptNodeRule("function_declaration", "function_expression", "arrow_function", "method_definition", "generator_function_declaration")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 100;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override TsRuleMatch? Check(TsNode node) =>
        node.EndLine - node.StartLine + 1 is var lines && lines > maximum && !Ts.IsInTest(node) && !(node.Parent?.Parent is { Kind: "call_expression" } call && (Ts.IsSuite(call) || Ts.IsTest(call))) && !node.Descendants().Any(d => d.Kind is "jsx_element" or "jsx_self_closing_element")
            ? At(node.Field("name") ?? node, $"This function has {lines} lines, above the maximum of {maximum}. Move parts to functions of their own.")
            : null;
}
