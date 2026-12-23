using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Empty constructors, and those that only pass their parameters to <c>super</c>.
/// </summary>
[LydiusRule(
    "typescript/useless-constructor",
    FindingKind.Sast,
    "Constructor that does nothing",
    Severity.Info,
    "Empty constructors, and those that only pass their parameters to super.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6647",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class UselessConstructorRule() : TypeScriptNodeRule("method_definition")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("name")?.Text == "constructor" && node.Field("body") is { } body && !body.NamedChildren.Any(c => c.Kind == "comment") && !node.NamedChildren.Any(c => c.Kind == "accessibility_modifier") && node.Parent?.Parent is { } type && type.NamedChildren.Any(c => c.Kind == "class_heritage" && c.Text.StartsWith("extends", StringComparison.Ordinal)) is var isDerived
            && !Ts.Parameters(node).Exists(p => p.NamedChildren.Any(c => c.Kind is "accessibility_modifier" or "decorator") || p.Children.Any(c => c.Kind == "readonly")) && !type.NamedChildren.Concat(type.Parent?.NamedChildren ?? []).Any(c => c.Kind == "decorator" && Ts.Parameters(node).Count > 0)
            && (Ts.Statements(body).Count == 0 && !isDerived && Ts.Parameters(node).Count == 0 || Ts.Only(body) is { Kind: "expression_statement" } only && only.NamedChildren.First() is { Kind: "call_expression" } call && call.Field("function")?.Kind == "super" && Ts.Args(call).Select(a => a.Text.TrimStart('.')).SequenceEqual(Ts.Parameters(node).Select(p => p.Text.TrimStart('.')), StringComparer.Ordinal))
            ? At(node, "The class gets the same without it. Remove it.")
            : null;
}
