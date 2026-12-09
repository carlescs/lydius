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
    public const string AllowMarker = "lydius:allow";

    /// <summary>Bigger files are bundles, reports or data, not code people maintain.</summary>
    public const int MaxFileBytes = 1024 * 1024;

    /// <summary>A line this long means minified or generated code.</summary>
    private const int MaxLineLength = 1000;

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
        int html = 0, css = 0, skipped = 0, allowed = 0;

        foreach (var file in workspace.EnumerateFiles(options))
        {
            ct.ThrowIfCancellationRequested();
            if (WebSyntaxTree.LanguageFor(file) is not { } language)
            {
                continue;
            }

            var path = workspace.GetRelativePath(file);
            if (IsSkippedName(path) || new FileInfo(file).Length > MaxFileBytes)
            {
                skipped++;
                continue;
            }

            var text = await TryReadTextAsync(file, path, problems, ct);
            if (text is null)
            {
                continue;
            }

            if (IsGeneratedOrMinified(text))
            {
                skipped++;
                continue;
            }

            if (language == WebLanguage.Html)
            {
                html++;
            }
            else
            {
                css++;
            }

            if (htmlRules.Count == 0 && cssRules.Count == 0)
            {
                continue;
            }

            allowed += Keep(Analyze(path, text, language, ct), text.Split('\n'), fingerprints, findings);
        }

        return new WebResult(
            [.. findings.OrderBy(f => f.Location.FilePath, StringComparer.Ordinal).ThenBy(f => f.Location.StartLine)],
            html,
            css,
            skipped,
            allowed,
            problems);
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
                findings.Add(ToFinding(rule.Id, rule.Severity, rule.HelpUri, path, match, HtmlSymbol(match.Node)));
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
                findings.Add(ToFinding(rule.Id, rule.Severity, rule.HelpUri, path, match, CssSymbol(match.Node)));
            }
        }
    }

    private static Finding ToFinding(string id, Severity severity, Uri? helpUri, string path, WebRuleMatch match, string? symbol) => new()
    {
        RuleId = id,
        Kind = FindingKind.Sast,
        Severity = match.Severity ?? severity,
        Message = match.Message,
        Location = new SourceLocation(path, match.Node.StartLine, match.Node.EndLine),
        Fingerprint = Fingerprint.Compute(id, path, symbol, match.Node.Text),
        HelpUri = helpUri,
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

    /// <summary>Adds the findings not seen before to <paramref name="findings"/>, leaving out those allowed inline; returns how many were allowed.</summary>
    private static int Keep(IEnumerable<Finding> found, string[] lines, HashSet<string> fingerprints, List<Finding> findings)
    {
        var allowed = 0;
        foreach (var finding in found.Where(f => fingerprints.Add(f.Fingerprint.Value)))
        {
            if (IsAllowed(lines, finding.Location.StartLine ?? 1))
            {
                allowed++;
            }
            else
            {
                findings.Add(finding);
            }
        }

        return allowed;
    }

    private static async Task<string?> TryReadTextAsync(string file, string path, List<string> problems, CancellationToken ct)
    {
        try
        {
            return await File.ReadAllTextAsync(file, ct);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            problems.Add($"{path}: {ex.Message}");
            return null;
        }
    }

    /// <summary>Minified files and bundles are built from sources scanned elsewhere.</summary>
    internal static bool IsSkippedName(string path)
    {
        var name = Path.GetFileName(path).ToLowerInvariant();
        return name.Contains(".min.", StringComparison.Ordinal) || name.Contains(".bundle.", StringComparison.Ordinal);
    }

    /// <summary>Files marked <c>@generated</c> or <c>&lt;auto-generated</c> near the top, and minified code (very long lines).</summary>
    internal static bool IsGeneratedOrMinified(string text)
    {
        var head = text.AsSpan(0, Math.Min(text.Length, 2000));
        if (head.Contains("@generated", StringComparison.Ordinal) || head.Contains("<auto-generated", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        foreach (var line in text.AsSpan().EnumerateLines())
        {
            if (line.Length > MaxLineLength)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The marker in an HTML (<c>&lt;!--</c>) or CSS (<c>/*</c>) comment on the line or the line above.</summary>
    private static bool IsAllowed(string[] lines, int line) =>
        Enumerable.Range(line - 2, 2)
            .Where(i => i >= 0 && i < lines.Length)
            .Any(i => lines[i].Contains(AllowMarker, StringComparison.Ordinal)
                && (lines[i].Contains("<!--", StringComparison.Ordinal) || lines[i].Contains("/*", StringComparison.Ordinal)));

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
