using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Methods whose only results are <c>this</c> and whose return type names the class: in a derived class the type is
/// wrong.
/// </summary>
[LydiusRule(
    "typescript/this-return-type",
    FindingKind.Sast,
    "Method that returns this declared with the class name",
    Severity.Info,
    "Methods whose only results are this and whose return type names the class: in a derived class the type is wrong.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6565",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class ThisReturnTypeRule() : TypeScriptNodeRule("method_definition")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("return_type")?.NamedChildren.FirstOrDefault() is { Kind: "type_identifier" } type && node.Parent?.Parent?.Field("name")?.Text == type.Text && node.Field("body") is { } body && Ts.Own(body).Where(n => n.Kind == "return_statement").ToList() is { Count: > 0 } returns && returns.TrueForAll(r => r.NamedChildren.FirstOrDefault()?.Kind == "this") && !node.Children.Any(c => c.Kind == "static")
            ? At(type, "In a derived class this is the wrong type. Write this.")
            : null;
}
