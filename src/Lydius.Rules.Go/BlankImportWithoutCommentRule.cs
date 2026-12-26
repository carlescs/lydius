using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Imports for their side effects only (_ "pkg") without a comment, in a package that is not a program.
/// </summary>
[LydiusRule(
    "go/blank-import-without-comment",
    FindingKind.Sast,
    "Blank import without a reason",
    Severity.Info,
    "Imports for their side effects only (_ \"pkg\") without a comment, in a package that is not a program.",
    HelpUri = "https://go.dev/wiki/CodeReviewComments#import-blank",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class BlankImportWithoutCommentRule() : GoNodeRule("import_spec")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (node.Field("name")?.Kind != "blank_identifier" || G.IsMain(node.Tree) || node.Tree.Package == "tools" || GoSyntaxTree.StringValue(node.Field("path")) is "embed" or "unsafe" or "C")
        {
            return null;
        }

        // A comment above a group of blank imports explains them all.
        var siblings = node.Parent!.NamedChildren.ToList();
        var index = siblings.FindIndex(node.Equals);
        while (index > 0 && siblings[index - 1].Kind == "import_spec" && siblings[index - 1].EndLine == siblings[index].StartLine - 1)
        {
            index--;
        }

        var isExplained = node.Tree.Nodes("comment").Any(c => c.StartLine == node.StartLine || c.EndLine >= siblings[index].StartLine - 1 && c.EndLine < node.StartLine);
        return isExplained ? null : At(node, "Say in a comment what importing this does.");
    }
}
