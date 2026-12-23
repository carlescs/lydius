using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a.parentNode.removeChild(a)</c>, where <c>a.remove()</c> says it.
/// </summary>
[LydiusRule(
    "typescript/remove-child",
    FindingKind.Sast,
    "Element removed through its parent",
    Severity.Info,
    "a.parentNode.removeChild(a), where a.remove() says it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7762",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class RemoveChildRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) == "removeChild" && Ts.Args(node) is [var child] && Calls.Receiver(node)?.Text is { } parent && (parent.TrimEnd('!', '?') == child.Text + ".parentNode" || parent.TrimEnd('!', '?') == child.Text + ".parentElement") ? At(node, $"Write {child.Text}.remove().") : null;
}
