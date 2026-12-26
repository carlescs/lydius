using System.Text.RegularExpressions;
using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Files that do not start with a copyright or license comment.
/// </summary>
[LydiusRule(
    "go/missing-license-header",
    FindingKind.Sast,
    "File without a license header",
    Severity.Info,
    "Files that do not start with a copyright or license comment.",
    HelpUri = "https://go.dev/wiki/CodeReviewComments#package-comments",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed partial class MissingLicenseHeaderRule() : GoNodeRule("package_clause")
{
    protected override GoRuleMatch? Check(GoNode node) =>
        node.Tree.Nodes("comment").TakeWhile(c => c.StartIndex < node.StartIndex).Any(c => License().IsMatch(c.Text)) ? null : At(node, "Start the file with the project's copyright or license comment.");

    [GeneratedRegex("copyright|license|licence|SPDX|©", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex License();
}
