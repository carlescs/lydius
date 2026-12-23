using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Browsers ignore <c>@import</c> that does not come first.
/// </summary>
[LydiusRule(
    "css/late-import",
    FindingKind.Sast,
    "@import after other rules",
    Severity.High,
    "Browsers ignore @import that does not come first.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-8778",
    Group = "Reliability")]
public sealed class LateImportRule() : CssNodeRule("import_statement")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        node.Parent?.Kind == "stylesheet" && node.Parent.NamedChildren.TakeWhile(c => !c.Equals(node)).Any(c => c.Kind is "rule_set" or "media_statement" or "keyframes_statement" or "supports_statement" || Css.AtRule(c) is "font-face" or "page") ? At(node, "Browsers ignore this. Move it to the top of the file.") : null;
}
