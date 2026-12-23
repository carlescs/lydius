using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Names imported that the file never mentions again.
/// </summary>
[LydiusRule(
    "typescript/unused-import",
    FindingKind.Sast,
    "Import never used",
    Severity.Low,
    "Names imported that the file never mentions again.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1128",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class UnusedImportRule() : TypeScriptNodeRule("import_specifier", "namespace_import", "import_clause")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Ancestors().Any(a => a.Kind == "export_statement"))
        {
            return null;
        }

        var name = node.Kind switch
        {
            "import_specifier" => node.Field("alias") ?? node.Field("name"),
            "namespace_import" => node.NamedChildren.LastOrDefault(),
            _ => node.NamedChildren.FirstOrDefault(c => c.Kind == "identifier"),
        };

        // JSX needs React in scope with the classic transform, and comments may use types in JSDoc.
        return name is { Kind: "identifier" } && name.Text != "React" && Ts.Count(node.Tree, name.Text) == 1 && !node.Tree.Nodes("comment").Any(c => c.Text.Contains(name.Text, StringComparison.Ordinal) && c.Text.StartsWith("/**", StringComparison.Ordinal))
            && !node.Tree.Nodes("jsx_namespace_name", "nested_identifier").Any(n => n.Text.StartsWith(name.Text, StringComparison.Ordinal))
            ? At(name, $"Nothing uses {name.Text}. Remove the import.")
            : null;
    }
}
