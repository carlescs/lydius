using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>window.a</c>, <c>self.a</c> and <c>global.a</c> each work in some places; <c>globalThis</c> works everywhere.
/// </summary>
[LydiusRule(
    "typescript/window-global",
    FindingKind.Sast,
    "window or global instead of globalThis",
    Severity.Info,
    "window.a, self.a and global.a each work in some places; globalThis works everywhere.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7764",
    Group = "Modernization",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class WindowGlobalRule() : TypeScriptNodeRule("member_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("object") is { Kind: "identifier", Text: "window" or "self" or "global" } name && Ts.Declared(node.Tree, name.Text).Count == 0 ? At(name, "globalThis works in browsers, workers and Node.js.") : null;
}
