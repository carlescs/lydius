using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>color: --main</c>: browsers ignore it, as only <c>var(--main)</c> gives the value.
/// </summary>
[LydiusRule(
    "css/custom-property-without-var",
    FindingKind.Sast,
    "Custom property used without var()",
    Severity.High,
    "color: --main: browsers ignore it, as only var(--main) gives the value.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-8765",
    Group = "Reliability")]
public sealed partial class CustomPropertyWithoutVarRule() : CssNodeRule("plain_value")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        node.Text.StartsWith("--", StringComparison.Ordinal) && node.Text.Length > 2 && node.Parent is { Kind: "declaration" } declaration && Css.Property(declaration) is var property && !property.StartsWith('-') && !Names().IsMatch(property) && Css.AtRule(Css.Owner(declaration)).Length == 0 && !node.Tree.Text.AsSpan(node.EndIndex).StartsWith("(", StringComparison.Ordinal) ? At(node, $"Write var({node.Text}).") : null;

    [GeneratedRegex(@"name|timeline|anchor|transition|animation|will-change|container|position|font-palette|try|src|scope|counter|list-style|grid|timeline|page|syntax|navigation", RegexOptions.CultureInvariant)]
    private static partial Regex Names();
}
