using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Playwright and Puppeteer waits for <c>networkidle</c>: polling and analytics keep the network busy, or it is idle
/// too early.
/// </summary>
[LydiusRule(
    "typescript/network-idle-wait",
    FindingKind.Sast,
    "Wait until the network is idle",
    Severity.Low,
    "Playwright and Puppeteer waits for networkidle: polling and analytics keep the network busy, or it is idle too early.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-9332",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class NetworkIdleWaitRule() : TypeScriptNodeRule("string")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        TsSyntaxTree.StringValue(node) is "networkidle" or "networkidle0" or "networkidle2" && node.Parent?.Kind is "arguments" or "pair" ? At(node, "The network says little about the page. Wait for the element the test needs.") : null;
}
