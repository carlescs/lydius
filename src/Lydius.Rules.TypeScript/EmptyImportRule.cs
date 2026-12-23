using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>import {} from 'a'</c>: write <c>import 'a'</c> if it is there for its effects, or remove it.
/// </summary>
[LydiusRule(
    "typescript/empty-import",
    FindingKind.Sast,
    "Import or export of nothing",
    Severity.Info,
    "import {} from 'a': write import 'a' if it is there for its effects, or remove it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7787",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class EmptyImportRule() : TypeScriptNodeRule("named_imports", "export_clause")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        !node.NamedChildren.Any() && !(node.Kind == "export_clause" && node.Parent?.Field("source") is null) ? At(node, "Write import '…' if it is there for its effects, or remove it.") : null;
}
