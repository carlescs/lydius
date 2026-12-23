using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Imports of a type or static member that the file never names, also not in its comments, and imports of
/// <c>java.lang</c>.
/// </summary>
[LydiusRule(
    "java/unused-import",
    FindingKind.Sast,
    "Unused import",
    Severity.Info,
    "Imports of a type or static member that the file never names, also not in its comments, and imports of java.lang.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1128",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class UnusedImportRule() : JavaNodeRule("import_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.FirstOrDefault() is { Kind: "scoped_identifier" } imported && !node.NamedChildren.Any(c => c.Kind == "asterisk") && imported.Field("name") is { } name && (J.Count(node.Tree, name.Text) == node.Tree.Nodes("import_declaration").SelectMany(i => i.Descendants("identifier")).Count(i => i.Text == name.Text) && !node.Tree.Nodes("block_comment", "line_comment").Any(c => c.Text.Contains(name.Text, StringComparison.Ordinal)) || imported.Text == $"java.lang.{name.Text}") ? At(node, $"Nothing uses {name.Text}. Remove the import.") : null;
}
