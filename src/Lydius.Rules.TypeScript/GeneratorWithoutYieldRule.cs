using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>function*</c> whose body never yields: callers get an iterator without elements.
/// </summary>
[LydiusRule(
    "typescript/generator-without-yield",
    FindingKind.Sast,
    "Generator without yield",
    Severity.Low,
    "function* whose body never yields: callers get an iterator without elements.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3531",
    Group = "Reliability")]
public sealed class GeneratorWithoutYieldRule() : TypeScriptNodeRule("generator_function_declaration", "generator_function", "method_definition")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        (node.Kind != "method_definition" || node.Children.Any(c => c.Kind == "*")) && node.Field("body") is { } body && Ts.Statements(body).Count > 0 && !Ts.Own(body).Any(n => n.Kind == "yield_expression") ? At(node, "This never yields. Add a yield, or make it an ordinary function.") : null;
}
