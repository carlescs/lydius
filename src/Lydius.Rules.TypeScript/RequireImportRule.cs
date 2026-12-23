using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>require()</c> calls in files that also use <c>import</c> or <c>export</c>.
/// </summary>
[LydiusRule(
    "typescript/require-import",
    FindingKind.Sast,
    "require in a module",
    Severity.Low,
    "require() calls in files that also use import or export.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3533",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class RequireImportRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) == "require" && Ts.Args(node) is [{ Kind: "string" }] && node.Tree.Nodes("import_statement", "export_statement").Any() && !node.Tree.Nodes("identifier").Any(i => i.Text == "createRequire") ? At(node, "Use import, as the rest of the file.") : null;
}
