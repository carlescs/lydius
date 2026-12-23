using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;

namespace Lydius.Analyzers.Web;

/// <summary>The outcome of an HTML and CSS scan.</summary>
/// <param name="HtmlFileCount">HTML files analyzed.</param>
/// <param name="CssFileCount">CSS files analyzed.</param>
/// <param name="Skipped">Files left out: minified, bundled or generated files and files over the size limit.</param>
/// <param name="Allowed">Findings dropped by a <c>lydius:allow</c> comment.</param>
/// <param name="Problems">Files that could not be read, for warnings.</param>
public sealed record WebResult(IReadOnlyList<Finding> Findings, int HtmlFileCount, int CssFileCount, int Skipped, int Allowed, IReadOnlyList<string> Problems);

/// <summary>
/// Runs HTML rules (<see cref="IHtmlRule"/>) on every <c>.html</c> and <c>.htm</c> file of the workspace, and CSS rules
/// (<see cref="ICssRule"/>) on every <c>.css</c> file and the CSS of HTML <c>&lt;style&gt;</c> elements, parsed with
/// tree-sitter (ADR 0047). The rules come from plugins.
/// </summary>
public sealed partial class WebAnalyzer(IReadOnlyList<IHtmlRule> htmlRules, IReadOnlyList<ICssRule> cssRules) : IAnalyzer
{
    /// <summary>A comment containing this, on the finding's first line or the line above, suppresses it.</summary>
    public const string AllowMarker = SourceFiles.AllowMarker;

    private readonly IReadOnlyList<IHtmlRule> htmlRules = htmlRules ?? throw new ArgumentNullException(nameof(htmlRules));
    private readonly IReadOnlyList<ICssRule> cssRules = cssRules ?? throw new ArgumentNullException(nameof(cssRules));

    public IReadOnlyList<IHtmlRule> HtmlRules => htmlRules;

    public IReadOnlyList<ICssRule> CssRules => cssRules;

    public string Id => "web";

    public async Task<IReadOnlyList<Finding>> AnalyzeAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct) =>
        (await ScanAsync(workspace, options, ct)).Findings;

    public async Task<WebResult> ScanAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(options);

        var findings = new List<Finding>();
        var fingerprints = new HashSet<string>(StringComparer.Ordinal);
        var problems = new List<string>();
        var counts = new int[2]; // files analyzed, by WebLanguage
        int skipped = 0, allowed = 0;

        foreach (var file in workspace.EnumerateFiles(options))
        {
            ct.ThrowIfCancellationRequested();
            if (WebSyntaxTree.LanguageFor(file) is not { } language)
            {
                continue;
            }

            var path = workspace.GetRelativePath(file);
            var (text, isSkipped) = await ReadAsync(file, path, problems, ct);
            if (isSkipped)
            {
                skipped++;
                continue;
            }

            if (text is null)
            {
                continue;
            }

            counts[(int)language]++;
            if (htmlRules.Count > 0 || cssRules.Count > 0)
            {
                allowed += SourceFiles.Keep(Analyze(path, text, language, ct), text.Split('\n'), fingerprints, findings, "<!--", "/*");
            }
        }

        return new WebResult(
            [.. findings.OrderBy(f => f.Location.FilePath, StringComparer.Ordinal).ThenBy(f => f.Location.StartLine)],
            counts[(int)WebLanguage.Html],
            counts[(int)WebLanguage.Css],
            skipped,
            allowed,
            problems);
    }

    /// <summary>
    /// The file's text; skipped for minified, bundled, generated and oversized files; neither for a file that could not be
    /// read (its problem is added to <paramref name="problems"/>).
    /// </summary>
    private static async Task<(string? Text, bool Skipped)> ReadAsync(string file, string path, List<string> problems, CancellationToken ct)
    {
        if (SourceFiles.IsMinifiedOrBundledName(path) || SourceFiles.IsTooLarge(file))
        {
            return (null, true);
        }

        var text = await SourceFiles.TryReadTextAsync(file, path, problems, ct);
        return text is not null && SourceFiles.IsGeneratedOrMinified(text) ? (null, true) : (text, false);
    }

    /// <summary>Runs the rules on one file. <paramref name="path"/> is relative to the workspace root.</summary>
    internal List<Finding> Analyze(string path, string text, WebLanguage language, CancellationToken ct)
    {
        var findings = new List<Finding>();
        if (language == WebLanguage.Css)
        {
            AnalyzeCss(path, text, 0, findings, ct);
            return findings;
        }

        // The tree is disposed here, so findings are built before this returns.
        using var tree = WebSyntaxTree.Parse(text, WebLanguage.Html);
        foreach (var rule in htmlRules)
        {
            foreach (var match in rule.Analyze(tree, ct))
            {
                findings.Add(ToFinding(RuleInfo.Of(rule), path, match, HtmlSymbol(match.Node)));
            }
        }

        if (cssRules.Count > 0)
        {
            foreach (var style in tree.Elements().Where(e => e.TagName == "style"))
            {
                if (style.Node.NamedChildren.FirstOrDefault(c => c.Kind == "raw_text") is { } css)
                {
                    AnalyzeCss(path, css.Text, css.StartLine - 1, findings, ct);
                }
            }
        }

        return findings;
    }

    private void AnalyzeCss(string path, string text, int lineOffset, List<Finding> findings, CancellationToken ct)
    {
        using var tree = WebSyntaxTree.Parse(text, WebLanguage.Css, lineOffset);
        foreach (var rule in cssRules)
        {
            foreach (var match in rule.Analyze(tree, ct))
            {
                findings.Add(ToFinding(RuleInfo.Of(rule), path, match, CssSymbol(match.Node)));
            }
        }
    }

    /// <summary>What a finding takes from its rule, HTML or CSS.</summary>
    private readonly record struct RuleInfo(string Id, Severity Severity, Uri? HelpUri, bool IsSecurityHotspot, bool IsCodeSmell)
    {
        public static RuleInfo Of(IHtmlRule rule) => new(rule.Id, rule.Severity, rule.HelpUri, rule.IsSecurityHotspot, rule.IsCodeSmell);

        public static RuleInfo Of(ICssRule rule) => new(rule.Id, rule.Severity, rule.HelpUri, rule.IsSecurityHotspot, rule.IsCodeSmell);
    }

    private static Finding ToFinding(RuleInfo rule, string path, WebRuleMatch match, string? symbol) => new()
    {
        RuleId = rule.Id,
        Kind = FindingKind.Sast,
        IsSecurityHotspot = rule.IsSecurityHotspot,
        IsCodeSmell = rule.IsCodeSmell,
        Severity = match.Severity ?? rule.Severity,
        Message = match.Message,
        Location = new SourceLocation(path, match.Node.StartLine, match.Node.EndLine),
        Fingerprint = Fingerprint.Compute(rule.Id, path, symbol, match.Node.Text),
        HelpUri = rule.HelpUri,
    };

    /// <summary>
    /// The ids of the elements containing the node, as <c>#main #nav</c>; null when none has one. Elements have no
    /// names, so moving markup within a file keeps its fingerprint unless it moves to another element with an id.
    /// </summary>
    internal static string? HtmlSymbol(WebNode node)
    {
        var ids = node.Ancestors()
            .Where(a => a.Kind is "element" or "script_element" or "style_element")
            .Select(HtmlElement.Create)
            .Select(e => e?.Value("id"))
            .Where(id => !string.IsNullOrEmpty(id))
            .Reverse()
            .Select(id => "#" + id)
            .ToList();
        return ids.Count == 0 ? null : string.Join(' ', ids);
    }

    /// <summary>The selectors of the rule containing the node, under its at-rules: <c>@media (min-width: 40rem) .nav a</c>.</summary>
    internal static string? CssSymbol(WebNode node)
    {
        var parts = new[] { node }.Concat(node.Ancestors())
            .Select(n => n.Kind switch
            {
                "rule_set" => n.NamedChildren.FirstOrDefault(c => c.Kind == "selectors")?.Text,
                "media_statement" or "supports_statement" or "at_rule" or "keyframes_statement" => Prelude(n),
                _ => null,
            })
            .OfType<string>()
            .Select(Normalize)
            .Reverse()
            .ToList();
        return parts.Count == 0 ? null : string.Join(' ', parts);
    }

    /// <summary>An at-rule up to its block: <c>@media (min-width: 40rem)</c>.</summary>
    private static string Prelude(WebNode atRule)
    {
        var text = atRule.Text;
        var brace = text.IndexOf('{', StringComparison.Ordinal);
        return brace < 0 ? text : text[..brace];
    }

    private static string Normalize(string text) => Whitespace().Replace(text, " ").Trim();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
