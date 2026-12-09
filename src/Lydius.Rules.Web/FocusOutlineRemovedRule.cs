using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>:focus</c> rules that remove the focused element's outline (<c>outline: none</c>, <c>outline: 0</c>,
/// <c>outline-style: none</c>, <c>outline-width: 0</c>) and put nothing in its place: keyboard users no longer see
/// where they are. Left out:
/// <list type="bullet">
/// <item>rules that also set a <c>box-shadow</c>, <c>border</c>, <c>background</c>, <c>text-decoration</c> or a later
/// outline;</item>
/// <item>selectors where the outline is not the focused element's (<c>a:focus::before</c>, <c>.list:focus .row</c>),
/// and <c>:focus-visible</c> and <c>:focus-within</c> rules;</item>
/// <item>the two ways to hide the outline only from mouse users: <c>:focus:not(:focus-visible)</c>, and a
/// <c>:focus</c> rule next to a <c>:focus-visible</c> rule for the same element in the same file.</item>
/// </list>
/// </summary>
[LydiusRule(
    "css/focus-outline-removed",
    FindingKind.Sast,
    "Focus outline removed",
    Severity.Low,
    ":focus rules that remove the outline without another focus style (WCAG 2.4.7).",
    HelpUri = "https://www.w3.org/WAI/WCAG22/Understanding/focus-visible.html",
    Group = "Accessibility")]
public sealed partial class FocusOutlineRemovedRule : ICssRule
{
    private static readonly string[] ReplacementPrefixes = ["box-shadow", "border", "background", "text-decoration"];

    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var rules = tree.Root.Descendants("rule_set")
            .Select(r => (Rule: r, Selectors: Split(r.NamedChildren.FirstOrDefault(c => c.Kind == "selectors")?.Text ?? string.Empty)))
            .ToList();
        var focusVisible = rules.SelectMany(r => r.Selectors)
            .Select(s => (Selector: s, Match: FocusVisible().Match(s))).Where(s => s.Match.Success)
            .Select(s => Collapse(s.Selector[..s.Match.Index])).ToHashSet(StringComparer.Ordinal);

        foreach (var (rule, selectors) in rules)
        {
            ct.ThrowIfCancellationRequested();
            var focused = selectors.Where(FocusesElement).ToList();
            if (focused.Count == 0 || focused.Any(s => focusVisible.Contains(Collapse(s[..Focus().Match(s).Index])))
                || rule.NamedChildren.FirstOrDefault(c => c.Kind == "block") is not { } block)
            {
                continue;
            }

            var declarations = block.NamedChildren.Where(c => c.Kind == "declaration").Select(d => (Node: d, Property: Property(d))).ToList();
            var outline = declarations.LastOrDefault(d => d.Property is "outline" or "outline-style" or "outline-width");
            if (outline.Node is not null && Removes(outline.Node)
                && !declarations.Any(d => ReplacementPrefixes.Any(p => d.Property.StartsWith(p, StringComparison.Ordinal))))
            {
                yield return new WebRuleMatch(
                    outline.Node,
                    "This :focus rule removes the outline and adds no other focus style, so keyboard users cannot see where focus is (WCAG 2.4.7). Restyle the outline, add a box-shadow, or move the rule to :focus:not(:focus-visible).");
            }
        }
    }

    /// <summary>Whether the selector's last compound (the element it styles) has <c>:focus</c> and no pseudo-element.</summary>
    private static bool FocusesElement(string selector)
    {
        var compound = LastCompound(selector);
        return Focus().IsMatch(compound) && !compound.Contains(":not(:focus-visible)", StringComparison.OrdinalIgnoreCase)
            && !PseudoElement().IsMatch(compound);
    }

    /// <summary>The part after the last combinator (space, <c>&gt;</c>, <c>+</c>, <c>~</c>) outside parentheses.</summary>
    private static string LastCompound(string selector)
    {
        var text = selector.Trim();
        var depth = 0;
        var start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            depth += text[i] switch { '(' or '[' => 1, ')' or ']' => -1, _ => 0 };
            if (depth == 0 && (char.IsWhiteSpace(text[i]) || text[i] is '>' or '+' or '~'))
            {
                start = i + 1;
            }
        }

        return text[start..];
    }

    /// <summary>The selectors of a list, split at commas outside parentheses.</summary>
    private static List<string> Split(string selectors)
    {
        var parts = new List<string>();
        var depth = 0;
        var start = 0;
        for (var i = 0; i < selectors.Length; i++)
        {
            depth += selectors[i] switch { '(' or '[' => 1, ')' or ']' => -1, _ => 0 };
            if (depth == 0 && selectors[i] == ',')
            {
                parts.Add(selectors[start..i]);
                start = i + 1;
            }
        }

        parts.Add(selectors[start..]);
        return parts;
    }

    private static string Collapse(string text) =>
        string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();

    private static string Property(WebNode declaration) =>
        declaration.NamedChildren.FirstOrDefault(c => c.Kind == "property_name")?.Text.ToLowerInvariant() ?? string.Empty;

    private static bool Removes(WebNode declaration)
    {
        var values = declaration.NamedChildren.Where(c => c.Kind is not ("property_name" or "important")).Select(c => c.Text.ToLowerInvariant()).ToList();
        return values is ["none" or "0" or "0px" or "0em" or "0rem"];
    }

    /// <summary><c>:focus</c>, not <c>:focus-visible</c> or <c>:focus-within</c>.</summary>
    [GeneratedRegex(@":focus(?![-\w])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Focus();

    [GeneratedRegex(@":focus-visible(?![-\w])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FocusVisible();

    [GeneratedRegex(@"::|:(before|after|first-line|first-letter)(?![-\w])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PseudoElement();
}
