using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Script elements created with an external <c>src</c> and no <c>integrity</c>: whoever controls that server runs
/// code in the page.
/// </summary>
[LydiusRule(
    "typescript/script-without-integrity",
    FindingKind.Sast,
    "Script from elsewhere without integrity",
    Severity.Low,
    "Script elements created with an external src and no integrity: whoever controls that server runs code in the page.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5725",
    Group = "Supply chain",
    IsSecurityHotspot = true)]
public sealed class ScriptWithoutIntegrityRule() : TypeScriptNodeRule("assignment_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("left") is { Kind: "member_expression" } left && left.Field("property")?.Text == "src" && left.Field("object") is { Kind: "identifier" } element && node.Field("right") is { } url && TsSyntaxTree.StringValue(url) is { } address
            && (address.StartsWith("https://", StringComparison.Ordinal) || address.StartsWith("//", StringComparison.Ordinal))
            && node.Tree.Nodes("variable_declarator").Any(d => d.Field("name")?.Text == element.Text && d.Field("value") is { Kind: "call_expression" } create && Calls.CalleeName(create) == "createElement" && Ts.Args(create) is [var tag, ..] && TsSyntaxTree.StringValue(tag) == "script")
            && !node.Tree.Nodes("member_expression").Any(m => m.Field("property")?.Text == "integrity")
            ? At(node, "Whoever controls that server runs code in this page. Set integrity and crossOrigin.")
            : null;
}
