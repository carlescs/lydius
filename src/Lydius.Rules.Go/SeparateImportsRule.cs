using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Imports written one by one instead of in one import block.
/// </summary>
[LydiusRule(
    "go/separate-imports",
    FindingKind.Sast,
    "Several import declarations",
    Severity.Info,
    "Imports written one by one instead of in one import block.",
    HelpUri = "https://go.dev/wiki/CodeReviewComments#imports",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class SeparateImportsRule() : GoNodeRule("import_declaration")
{
    protected override GoRuleMatch? Check(GoNode node) =>
        !node.NamedChildren.Any(c => c.Kind == "import_spec_list") && !IsC(node) && node.Tree.Nodes("import_declaration").FirstOrDefault(d => !IsC(d)) is { } first && !first.Equals(node)
            ? At(node, "Put the imports in one import ( … ) block.") : null;

    /// <summary><c>import "C"</c> stands alone, below its comment.</summary>
    private static bool IsC(GoNode declaration) => declaration.Descendants("import_spec").Any(s => GoSyntaxTree.StringValue(s.Field("path")) == "C");
}
