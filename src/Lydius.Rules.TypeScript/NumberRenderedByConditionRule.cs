using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>{list.length &amp;&amp; &lt;List /&gt;}</c>: when the list is empty, React shows <c>0</c>.
/// </summary>
[LydiusRule(
    "typescript/number-rendered-by-condition",
    FindingKind.Sast,
    "Condition that puts a 0 on the page",
    Severity.Medium,
    "{list.length && <List />}: when the list is empty, React shows 0.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6439",
    Group = "React")]
public sealed class NumberRenderedByConditionRule() : TypeScriptNodeRule("jsx_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent?.Kind == "jsx_element" && node.NamedChildren.FirstOrDefault() is { Kind: "binary_expression" } value && Ts.Op(value) == "&&" && value.Field("left") is { Kind: "member_expression" } left && left.Field("property")?.Text is "length" or "size" ? At(value, $"An empty list shows 0. Write {left.Text} > 0.") : null;
}
