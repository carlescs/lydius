using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// The same package imported again under another name, and names that repeat the package's own.
/// </summary>
[LydiusRule(
    "go/duplicate-import",
    FindingKind.Sast,
    "Package imported twice",
    Severity.Low,
    "The same package imported again under another name, and names that repeat the package's own.",
    HelpUri = "https://go.dev/wiki/CodeReviewComments#imports",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class DuplicateImportRule() : GoNodeRule("import_spec")
{
    protected override GoRuleMatch? Check(GoNode node)
    {
        if (GoSyntaxTree.StringValue(node.Field("path")) is not { } path || node.Field("name")?.Kind is "blank_identifier" or "dot")
        {
            return null;
        }

        if (node.Tree.Nodes("import_spec").TakeWhile(s => !s.Equals(node)).FirstOrDefault(s => GoSyntaxTree.StringValue(s.Field("path")) == path && s.Field("name")?.Kind is not ("blank_identifier" or "dot")) is { } first)
        {
            return At(node, $"Line {first.StartLine} already imports this package. Use one name for it.");
        }

        return node.Field("name") is { } name && name.Text == path[(path.LastIndexOf('/') + 1)..] && !path.Contains('.', StringComparison.Ordinal) ? At(node, "The package has this name already. Leave the name out.") : null;
    }
}
