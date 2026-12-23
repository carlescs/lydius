using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Two <c>@import</c>s of the same file under the same conditions.
/// </summary>
[LydiusRule(
    "css/duplicate-import",
    FindingKind.Sast,
    "Stylesheet imported twice",
    Severity.Low,
    "Two @imports of the same file under the same conditions.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-1128",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class DuplicateImportRule() : CssNodeRule("import_statement")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        Css.Prelude(node) is var prelude && node.Tree.Nodes("import_statement").TakeWhile(i => !i.Equals(node)).FirstOrDefault(i => Css.Prelude(i) == prelude) is { } first ? At(node, $"This is already imported on line {first.StartLine}. Remove one.") : null;
}
