using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Several files in <c>srcset</c>, some without a width (<c>480w</c>) or density (<c>2x</c>): browsers cannot choose.
/// </summary>
[LydiusRule(
    "html/srcset-without-descriptor",
    FindingKind.Sast,
    "srcset without sizes",
    Severity.Low,
    "Several files in srcset, some without a width (480w) or density (2x): browsers cannot choose.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-8697",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class SrcsetWithoutDescriptorRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName is "img" or "source" && element.Value("srcset") is { Length: > 0 } srcset && !Html.IsDynamic(srcset) && !srcset.Contains("data:", StringComparison.Ordinal) && srcset.Split(", ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) is { Length: > 1 } files && files.Count(f => !f.TrimEnd(',').Contains(' ', StringComparison.Ordinal)) > 1 ? At(element.Attribute("srcset")!.Node, "Browsers cannot choose between them. Add the width (480w) or density (2x) of each.") : null;
}
