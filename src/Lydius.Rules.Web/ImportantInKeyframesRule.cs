using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Browsers ignore declarations with <c>!important</c> in keyframes.
/// </summary>
[LydiusRule(
    "css/important-in-keyframes",
    FindingKind.Sast,
    "!important in @keyframes",
    Severity.Medium,
    "Browsers ignore declarations with !important in keyframes.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-4655",
    Group = "Reliability")]
public sealed class ImportantInKeyframesRule() : CssNodeRule("declaration")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        Css.IsImportant(node) && Css.Owner(node)?.Kind == "keyframe_block" ? At(node, "Browsers ignore this in keyframes. Remove !important.") : null;
}
