using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;script&gt;</c> as text in a script: the first <c>&lt;/script&gt;</c> ends both.
/// </summary>
[LydiusRule(
    "html/nested-script",
    FindingKind.Sast,
    "Script tag in a script",
    Severity.Medium,
    "<script> as text in a script: the first </script> ends both.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-4645",
    Group = "Reliability")]
public sealed partial class NestedScriptRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName == "script" && element.Node.NamedChildren.FirstOrDefault(c => c.Kind == "raw_text") is { } code && Nested().IsMatch(code.Text) ? At(element.Tag, "The first </script> ends both. Close this script before the next.") : null;

    [GeneratedRegex(@"^\s*<script\b", RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex Nested();
}
