using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Form fields without an accessible name: <c>&lt;input&gt;</c> (other than hidden fields and buttons),
/// <c>&lt;select&gt;</c> and <c>&lt;textarea&gt;</c> that are not inside a <c>&lt;label&gt;</c>, not named by a
/// <c>&lt;label for&gt;</c> in the same file, and have no <c>aria-label</c>, <c>aria-labelledby</c>, <c>title</c> or
/// <c>placeholder</c>, bound or written and not blank. Screen readers announce them as "edit text" with no hint of what to type.
/// Fields inside custom elements (<c>&lt;mat-form-field&gt;</c>), whose component may label them, fields with a bound
/// <c>id</c>, and fields hidden from assistive technology are left out.
/// </summary>
[LydiusRule(
    "html/missing-label",
    FindingKind.Sast,
    "Form field without a label",
    Severity.Low,
    "<input>, <select> and <textarea> elements without a label, aria-label, aria-labelledby, title or placeholder (WCAG 1.3.1, 4.1.2).",
    HelpUri = "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships.html",
    Group = "Accessibility")]
public sealed class MissingLabelRule : IHtmlRule
{
    private static readonly HashSet<string> UnlabelledInputTypes = new(StringComparer.OrdinalIgnoreCase) { "hidden", "submit", "reset", "button", "image" };

    private static readonly string[] NamingAttributes = ["aria-label", "aria-labelledby", "title", "placeholder"];

    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var elements = tree.Elements().ToList();
        var labels = elements.Where(e => e.TagName == "label").ToList();
        var labelledIds = labels.Select(l => l.Value("for")).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var boundFor = labels.Any(l => l.IsBound("for"));

        foreach (var element in elements)
        {
            ct.ThrowIfCancellationRequested();
            if (!IsField(element) || NamingAttributes.Any(n => HasName(element, n)) || IsHidden(element) || element.IsBound("id")
                || element.Value("id") is { } id && (labelledIds.Contains(id) || boundFor)
                || element.Ancestors().Any(a => a.TagName == "label" || a.TagName.Contains('-', StringComparison.Ordinal)))
            {
                continue;
            }

            yield return new WebRuleMatch(
                element.Tag,
                $"This <{element.TagName}> has no label, so screen readers do not say what it is for (WCAG 1.3.1, 4.1.2). Put it inside a <label>, point a <label for> at its id, or add aria-label.");
        }
    }

    private static bool IsField(HtmlElement element) => element.TagName switch
    {
        "select" or "textarea" => true,
        "input" => !element.IsBound("type") && !UnlabelledInputTypes.Contains(element.Value("type") ?? "text"),
        _ => false,
    };

    private static bool HasName(HtmlElement element, string name) =>
        element.IsBound(name) || !string.IsNullOrWhiteSpace(element.Value(name));

    private static bool IsHidden(HtmlElement element) =>
        element.Has("hidden")
        || string.Equals(element.Value("aria-hidden"), "true", StringComparison.OrdinalIgnoreCase)
        || element.Value("role")?.ToLowerInvariant() is "presentation" or "none";
}
