using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Express apps that keep the <c>X-Powered-By</c> header: they neither use Helmet nor turn it off.
/// </summary>
[LydiusRule(
    "typescript/version-disclosed",
    FindingKind.Sast,
    "Server says what it runs on",
    Severity.Info,
    "Express apps that keep the X-Powered-By header: they neither use Helmet nor turn it off.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5689",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class VersionDisclosedRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("function") is { Kind: "identifier" } callee && node.Tree.Resolve(callee) is { Module: "express", Name: "default" or "*" } && Ts.Args(node).Count == 0 && node.Parent is { Kind: "variable_declarator" }
            && !node.Tree.Imports.Values.Any(i => i.Module is "helmet" or "lusca" or "hide-powered-by") && !node.Tree.Nodes("string").Any(s => TsSyntaxTree.StringValue(s)?.Equals("x-powered-by", StringComparison.OrdinalIgnoreCase) == true)
            ? At(node, "Every answer says X-Powered-By: Express, which helps attackers choose. Turn it off with app.disable('x-powered-by').")
            : null;
}
