using System.Globalization;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// A viewport <c>&lt;meta&gt;</c> that stops users from zooming: <c>user-scalable=no</c> (or <c>0</c>) or a
/// <c>maximum-scale</c> below 2. People with low vision cannot enlarge the text to read it.
/// </summary>
[LydiusRule(
    "html/zoom-disabled",
    FindingKind.Sast,
    "Zoom disabled",
    Severity.Low,
    "<meta name=\"viewport\"> with user-scalable=no or a maximum-scale below 2 (WCAG 1.4.4).",
    HelpUri = "https://www.w3.org/WAI/WCAG22/Understanding/resize-text.html",
    Group = "Accessibility")]
public sealed class ZoomDisabledRule : IHtmlRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var element in tree.Elements())
        {
            ct.ThrowIfCancellationRequested();
            if (element.TagName != "meta" || !string.Equals(element.Value("name"), "viewport", StringComparison.OrdinalIgnoreCase)
                || element.Value("content") is not { } content)
            {
                continue;
            }

            if (Reason(Settings(content)) is { } reason)
            {
                yield return new WebRuleMatch(
                    element.Tag,
                    $"The viewport sets {reason}, so users cannot zoom in to read the page (WCAG 1.4.4). Remove it.");
            }
        }
    }

    /// <summary>The setting that stops zooming: <c>user-scalable=no</c>, or a <c>maximum-scale</c> below 2; null when none does.</summary>
    private static string? Reason(Dictionary<string, string> settings)
    {
        if (settings.GetValueOrDefault("user-scalable") is "no" or "0")
        {
            return "user-scalable=no";
        }

        return settings.TryGetValue("maximum-scale", out var max)
            && double.TryParse(max, NumberStyles.Float, CultureInfo.InvariantCulture, out var scale) && scale < 2
            ? $"maximum-scale={max}"
            : null;
    }

    /// <summary><c>width=device-width, initial-scale=1</c> as a dictionary, keys and values lower case.</summary>
    private static Dictionary<string, string> Settings(string content)
    {
        var settings = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var part in content.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = part.Split('=', 2);
            if (pair.Length == 2)
            {
                settings[pair[0].Trim().ToLowerInvariant()] = pair[1].Trim().ToLowerInvariant();
            }
        }

        return settings;
    }
}
