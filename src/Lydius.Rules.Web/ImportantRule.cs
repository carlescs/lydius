using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Declarations that win over all others, until one with <c>!important</c> too.
/// </summary>
[LydiusRule(
    "css/important",
    FindingKind.Sast,
    "!important",
    Severity.Info,
    "Declarations that win over all others, until one with !important too.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-9423",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ImportantRule() : CssNodeRule("important")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        At(node, "Only another !important can override this. Use a selector that is specific enough.");
}
