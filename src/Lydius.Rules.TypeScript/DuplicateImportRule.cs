using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Two <c>import</c> statements of the same kind from the same module.
/// </summary>
[LydiusRule(
    "typescript/duplicate-import",
    FindingKind.Sast,
    "Module imported twice",
    Severity.Low,
    "Two import statements of the same kind from the same module.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3863",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class DuplicateImportRule() : TypeScriptNodeRule("import_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("source")?.Text is { } source && IsType(node) is var type && node.NamedChildren.Any(c => c.Kind == "import_clause") && !node.Descendants("namespace_import").Any() && node.Tree.Nodes("import_statement").TakeWhile(i => !i.Equals(node)).Any(i => i.Field("source")?.Text == source && IsType(i) == type && i.NamedChildren.Any(c => c.Kind == "import_clause") && !i.Descendants("namespace_import").Any())
            ? At(node, "The file already imports from this module. Join the two.")
            : null;

    private static bool IsType(TsNode import) => import.Children.Any(c => c.Kind == "type");
}
