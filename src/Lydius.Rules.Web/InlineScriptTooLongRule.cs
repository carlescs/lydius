using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;script&gt;</c> elements with more lines of code than the maximum.
/// </summary>
[LydiusRule(
    "html/inline-script-too-long",
    FindingKind.Sast,
    "Script in a page that is too long",
    Severity.Info,
    "<script> elements with more lines of code than the maximum.",
    HelpUri = "https://developer.mozilla.org/en-US/docs/Web/HTML/Element/script",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum lines", "The highest number of lines a script in a page may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 10000)]
public sealed class InlineScriptTooLongRule(RuleParameters? parameters = null) : HtmlElementRule
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 20;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName == "script" && element.Node.NamedChildren.FirstOrDefault(c => c.Kind == "raw_text")?.Text.Trim().AsSpan().Count('\n') + 1 is { } lines && lines > maximum ? At(element.Tag, $"This script has {lines} lines, above the maximum of {maximum}. Move it to a file, which can be tested and cached.") : null;
}
