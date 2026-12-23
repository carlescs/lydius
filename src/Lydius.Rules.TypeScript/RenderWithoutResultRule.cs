using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>render()</c> methods of React components without a <c>return</c>.
/// </summary>
[LydiusRule(
    "typescript/render-without-result",
    FindingKind.Sast,
    "render that returns nothing",
    Severity.High,
    "render() methods of React components without a return.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6435",
    Group = "React")]
public sealed class RenderWithoutResultRule() : TypeScriptNodeRule("method_definition")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("name")?.Text == "render" && node.Parent?.Parent?.NamedChildren.FirstOrDefault(c => c.Kind == "class_heritage")?.Text is { } parent && parent.Contains("Component", StringComparison.Ordinal) && node.Field("body") is { } body && !Ts.Own(body).Any(n => n.Kind is "return_statement" or "throw_statement") ? At(node.Field("name")!, "React throws when render returns nothing. Return an element or null.") : null;
}
