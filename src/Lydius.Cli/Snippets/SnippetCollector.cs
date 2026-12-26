using System.Text;
using System.Text.RegularExpressions;
using Lydius.Analyzers.CSharp;
using Lydius.Analyzers.Go;
using Lydius.Analyzers.Java;
using Lydius.Analyzers.TypeScript;
using Lydius.Analyzers.Secrets;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;

namespace Lydius.Cli.Snippets;

/// <summary>
/// The few lines of code around each finding, uploaded so the dashboard can show what a finding points at
/// (the server never sees the repository). Before anything leaves the build, every secret-shaped value in
/// the file is masked (<see cref="SecretRedactor"/>), and so are the string literals on the lines of the
/// file's secret and hard-coded credential findings, whose value is the finding, in every snippet.
/// </summary>
internal static partial class SnippetCollector
{
    /// <summary>Lines shown before and after the finding's lines.</summary>
    public const int ContextLines = 4;

    public const int MaxLines = 40;

    public const int MaxLineLength = 300;

    /// <summary>Larger files (bundles, generated code) get no snippets.</summary>
    public const int MaxFileBytes = 1024 * 1024;

    /// <summary>
    /// Rules whose findings are credentials in string literals: the literals on their lines are masked like secrets,
    /// and the CLI drops their findings where the secrets analyzer reported the same line.
    /// </summary>
    public static IReadOnlySet<string> CredentialRuleIds { get; } =
        new HashSet<string>(StringComparer.Ordinal)
        {
            CSharpAnalyzer.HardcodedCredentialRuleId,
            TypeScriptAnalyzer.HardcodedCredentialRuleId,
            JavaAnalyzer.HardcodedCredentialRuleId,
            GoAnalyzer.HardcodedCredentialRuleId,
        };

    /// <param name="secretRules">The rules whose matches are masked: every loaded secret rule, including ones the project turned off.</param>
    /// <returns>A snippet per finding, by reference; findings without a line or a readable file have none.</returns>
    public static async Task<IReadOnlyDictionary<Finding, CodeSnippet>> CollectAsync(
        string rootPath, IEnumerable<Finding> findings, IReadOnlyList<ISecretRule> secretRules, CancellationToken ct)
    {
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(rootPath));
        var snippets = new Dictionary<Finding, CodeSnippet>(ReferenceEqualityComparer.Instance);

        foreach (var file in findings.Where(f => f.Location.StartLine is > 0).GroupBy(f => f.Location.FilePath, StringComparer.Ordinal))
        {
            ct.ThrowIfCancellationRequested();
            if (await ReadLinesAsync(root, file.Key, secretRules, ct) is not { } lines)
            {
                continue;
            }

            MaskCredentialLines(lines, file);

            foreach (var finding in file)
            {
                if (Extract(lines, finding) is { } snippet)
                {
                    snippets[finding] = snippet;
                }
            }
        }

        return snippets;
    }

    internal static CodeSnippet? Extract(IReadOnlyList<string> lines, Finding finding)
    {
        int from;
        int to;
        if (finding.SnippetLines is { } range)
        {
            if (range.StartLine < 1 || range.StartLine > lines.Count)
            {
                return null;
            }

            from = range.StartLine;
            to = Math.Clamp(range.EndLine, from, lines.Count);
        }
        else
        {
            var start = finding.Location.StartLine ?? 0;
            if (start < 1 || start > lines.Count)
            {
                return null;
            }

            var end = Math.Clamp(finding.Location.EndLine ?? start, start, lines.Count);
            from = Math.Max(1, start - ContextLines);
            to = Math.Min(Math.Min(lines.Count, end + ContextLines), from + MaxLines - 1);
        }

        return Cut(lines, from, to);
    }

    /// <summary>Lines <paramref name="from"/> to <paramref name="to"/> (1-based, inclusive), long lines cut; null when too long.</summary>
    private static CodeSnippet? Cut(IReadOnlyList<string> lines, int from, int to)
    {
        var text = new StringBuilder();
        for (var number = from; number <= to; number++)
        {
            var line = lines[number - 1];
            if (line.Length > MaxLineLength)
            {
                line = line[..MaxLineLength] + "…";
            }

            text.Append(line);
            if (number < to)
            {
                text.Append('\n');
            }
        }

        return text.Length <= CodeSnippet.MaxLength ? new CodeSnippet(from, text.ToString()) : null;
    }

    /// <summary>
    /// Where the code of each fixed finding is now (ADR 0041): the region of its file that replaced the baseline's
    /// snippet, masked as <see cref="CollectAsync"/> masks snippets. The region of a fixed hard-coded credential has
    /// every string literal masked too: whatever made the rule stop matching, the value may still be there. A finding
    /// whose file is gone is reported as removed; one whose code is nowhere to be found, or whose file cannot be read,
    /// gets nothing.
    /// </summary>
    /// <param name="findings">This scan's findings, whose credential lines are masked in every region.</param>
    public static async Task<IReadOnlyList<UploadedFix>> CollectFixesAsync(
        string rootPath, IReadOnlyList<FixedFindingCode> fixedCode, IEnumerable<Finding> findings, IReadOnlyList<ISecretRule> secretRules, CancellationToken ct)
    {
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(rootPath));
        var findingsByFile = findings.ToLookup(f => f.Location.FilePath, StringComparer.Ordinal);
        var fixes = new List<UploadedFix>();

        foreach (var file in fixedCode.GroupBy(f => f.FilePath, StringComparer.Ordinal))
        {
            ct.ThrowIfCancellationRequested();
            var path = Path.GetFullPath(Path.Combine(root, file.Key));
            if (!path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                continue;
            }

            if (!File.Exists(path) && !Directory.Exists(path))
            {
                fixes.AddRange(file.Select(f => new UploadedFix(f.FindingId, null, FileRemoved: true)));
                continue;
            }

            if (await ReadLinesAsync(root, file.Key, secretRules, ct) is not { } lines)
            {
                continue;
            }

            MaskCredentialLines(lines, findingsByFile[file.Key]);

            fixes.AddRange(file.Select(fixedFinding => FixOf(fixedFinding, lines)).OfType<UploadedFix>());
        }

        return fixes;
    }

    /// <summary>The region where the fixed finding's code now stands, or null when it is nowhere to be found.</summary>
    private static UploadedFix? FixOf(FixedFindingCode fixedFinding, List<string> lines)
    {
        var before = fixedFinding.Snippet.Text.Split('\n');
        if (FixLocator.Locate(before, fixedFinding.Snippet.StartLine, lines) is not var (start, end))
        {
            return null;
        }

        IReadOnlyList<string> region = lines;
        if (CredentialRuleIds.Contains(fixedFinding.RuleId))
        {
            var masked = lines.ToList();
            for (var number = start; number <= end; number++)
            {
                masked[number - 1] = MaskStringLiterals(masked[number - 1]);
            }

            region = masked;
        }

        return Cut(region, start, end) is { } snippet ? new UploadedFix(fixedFinding.FindingId, snippet) : null;
    }

    /// <summary>
    /// Masks the string literals on the lines of the file's secret and hard-coded credential findings, in
    /// place: a snippet's context lines can be another finding's lines, so this is done for the whole file
    /// before any snippet is cut.
    /// </summary>
    internal static void MaskCredentialLines(List<string> lines, IEnumerable<Finding> fileFindings)
    {
        foreach (var finding in fileFindings.Where(f => f.Kind == FindingKind.Secret || CredentialRuleIds.Contains(f.RuleId)))
        {
            var start = finding.Location.StartLine ?? 0;
            var end = Math.Max(start, finding.Location.EndLine ?? start);
            for (var number = Math.Max(1, start); number <= Math.Min(end, lines.Count); number++)
            {
                lines[number - 1] = MaskStringLiterals(lines[number - 1]);
            }
        }
    }

    /// <summary>Replaces the characters inside quoted strings with the mask, keeping the quotes.</summary>
    internal static string MaskStringLiterals(string line) =>
        StringLiteral().Replace(line, m => m.Value[0] + new string(SecretRedactor.Mask, m.Length - 2) + m.Value[^1]);

    /// <returns>The file's lines with secrets masked, or null when it is outside the root, unreadable, binary,
    /// too large or could not be fully checked for secrets.</returns>
    private static async Task<List<string>?> ReadLinesAsync(string root, string relativePath, IReadOnlyList<ISecretRule> secretRules, CancellationToken ct)
    {
        var path = Path.GetFullPath(Path.Combine(root, relativePath));
        if (!path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            return null;
        }

        try
        {
            var info = new FileInfo(path);
            if (!info.Exists || info.Length > MaxFileBytes || info.LinkTarget is not null)
            {
                return null;
            }

            var bytes = await File.ReadAllBytesAsync(path, ct);
            if (bytes.AsSpan(0, Math.Min(bytes.Length, 8000)).Contains((byte)0))
            {
                return null;
            }

            using var reader = new StreamReader(new MemoryStream(bytes), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            var redacted = SecretRedactor.Redact(await reader.ReadToEndAsync(ct), secretRules);
            if (redacted is null)
            {
                return null;
            }

            // A final line break ends the last line; it does not start another.
            var lines = redacted.Split('\n').Select(l => l.TrimEnd('\r')).ToList();
            if (lines.Count > 1 && lines[^1].Length == 0)
            {
                lines.RemoveAt(lines.Count - 1);
            }

            return lines;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    [GeneratedRegex("""
        "(?:[^"\\]|\\.)*"|'(?:[^'\\]|\\.)*'|`(?:[^`\\]|\\.)*`
        """)]
    private static partial Regex StringLiteral();
}
