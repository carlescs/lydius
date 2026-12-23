using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Constructors of classes with <c>extends</c> that never call <c>super()</c>: creating an object throws.
/// </summary>
[LydiusRule(
    "typescript/missing-super-call",
    FindingKind.Sast,
    "Derived constructor without super()",
    Severity.High,
    "Constructors of classes with extends that never call super(): creating an object throws.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3854",
    Group = "Reliability")]
public sealed class MissingSuperCallRule() : TypeScriptNodeRule("method_definition")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("name")?.Text == "constructor" && node.Parent?.Parent is { } type && type.NamedChildren.Any(c => c.Kind == "class_heritage" && c.Text.StartsWith("extends", StringComparison.Ordinal)) && node.Field("body") is { } body
            && !body.Descendants("super").Any(s => s.Parent?.Kind == "call_expression") && !Ts.Own(body).Any(n => n.Kind is "throw_statement" || n.Kind == "return_statement" && n.NamedChildren.Any()) ? At(node, "this does not exist until super() runs, so creating one throws. Call super() first.") : null;
}
