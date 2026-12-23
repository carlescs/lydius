using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// There is no attribute <c>aria-role</c>.
/// </summary>
[LydiusRule(
    "html/aria-role-attribute",
    FindingKind.Sast,
    "aria-role instead of role",
    Severity.Medium,
    "There is no attribute aria-role.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-8720",
    Group = "Accessibility")]
public sealed class AriaRoleAttributeRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.Attribute("aria-role") is { } attribute ? At(attribute.Node, "There is no aria-role. Write role.") : null;
}
