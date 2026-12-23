using System.Text;
using System.Text.RegularExpressions;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;

namespace Lydius.Analyzers.Secrets;

/// <summary>The outcome of a secrets scan.</summary>
/// <param name="FilesScanned">Text files read (binary, oversized and allow-listed files are not counted).</param>
/// <param name="Allowed">Findings dropped by a fingerprint in the allowlist or an inline marker.</param>
/// <param name="Problems">Files that could not be scanned, for warnings.</param>
public sealed record SecretsResult(IReadOnlyList<Finding> Findings, int FilesScanned, int Allowed, IReadOnlyList<string> Problems);

/// <summary>
/// Finds hard-coded secrets in the workspace's text files with <see cref="ISecretRule"/>s, shipped in plugins. The secret
/// itself never leaves this class: messages name the kind of secret (and, for generic matches, the
/// variable), and the fingerprint is a hash.
/// </summary>
public sealed class SecretsAnalyzer : IAnalyzer
{
    /// <summary>Larger files (bundles, data dumps) are skipped.</summary>
    public const int MaxFileBytes = 1024 * 1024;

    private static readonly HashSet<string> BinaryExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".ico", ".webp", ".pdf", ".zip", ".gz", ".tgz", ".7z", ".rar", ".jar",
        ".dll", ".exe", ".so", ".dylib", ".pdb", ".nupkg", ".snk", ".woff", ".woff2", ".ttf", ".eot", ".otf", ".mp3", ".mp4",
        ".mov", ".avi", ".wasm", ".class", ".pyc",
    };

    private static readonly string[] PlaceholderMarkers =
        ["example", "placeholder", "changeme", "change_me", "dummy", "xxxxxx", "******", "${", "{{", "<", ">", "%("];

    private static readonly HashSet<string> PlaceholderValues = new(StringComparer.OrdinalIgnoreCase)
    {
        "password", "passwd", "secret", "token", "pass", "pwd",
    };

    /// <summary>Credentials that are public on purpose, such as local emulator keys.</summary>
    private static readonly HashSet<string> PublicValues = new(StringComparer.Ordinal)
    {
        // Azurite / Azure Storage Emulator account key, published in Microsoft's documentation.
        "Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==",
    };

    private readonly IReadOnlyList<ISecretRule> rules;

    /// <param name="rules">The rules to run; specific ones run first, then generic ones, each in id order.</param>
    public SecretsAnalyzer(IReadOnlyList<ISecretRule> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        this.rules = [.. rules.OrderBy(r => r.IsGeneric).ThenBy(r => r.Id, StringComparer.Ordinal)];
    }

    /// <summary>The rules this analyzer runs, in the order it runs them.</summary>
    public IReadOnlyList<ISecretRule> Rules => rules;

    public string Id => "secrets";

    public async Task<IReadOnlyList<Finding>> AnalyzeAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct) =>
        (await ScanAsync(workspace, options, ct)).Findings;

    public async Task<SecretsResult> ScanAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(options);

        var allowlist = SecretsAllowlist.Load(workspace.RootPath);
        var findings = new List<Finding>();
        var problems = new List<string>();
        var scanned = 0;
        var allowed = 0;

        foreach (var path in workspace.EnumerateFiles(options))
        {
            ct.ThrowIfCancellationRequested();
            var relativePath = workspace.GetRelativePath(path);
            if (IsSkipped(path, relativePath, allowlist))
            {
                continue;
            }

            var text = await TryReadTextAsync(path, relativePath, problems, ct);
            if (text is null)
            {
                continue;
            }

            scanned++;
            foreach (var (finding, inlineAllowed) in ScanText(relativePath, text, problems))
            {
                if (inlineAllowed || allowlist.Fingerprints.Contains(finding.Fingerprint.Value))
                {
                    allowed++;
                }
                else
                {
                    findings.Add(finding);
                }
            }
        }

        return new SecretsResult(findings, scanned, allowed, problems);
    }

    /// <summary>Findings in one file's text, deduplicated per rule and value, in order of appearance.</summary>
    internal IEnumerable<(Finding Finding, bool InlineAllowed)> ScanText(string relativePath, string text, List<string> problems)
    {
        var file = new ScannedText(relativePath, text, LineIndex.Create(text));
        var claimed = new List<(int Start, int End)>();
        var seen = new HashSet<(string RuleId, string Secret)>();
        var results = new List<(int Index, Finding Finding, bool InlineAllowed)>();

        foreach (var rule in rules)
        {
            if (MatchesOf(rule, relativePath, text, problems) is not { } matches)
            {
                continue;
            }

            foreach (Match match in matches)
            {
                var (secret, start, end) = SecretOf(match);
                if (Claim(rule, secret, start, end, claimed) && seen.Add((rule.Id, secret)))
                {
                    results.Add(Result(rule, file, match, secret, start, end));
                }
            }
        }

        return results.OrderBy(r => r.Index).Select(r => (r.Finding, r.InlineAllowed));
    }

    /// <summary>The "secret" group of the match (the whole match when it has none) and where it starts and ends.</summary>
    private static (string Secret, int Start, int End) SecretOf(Match match)
    {
        Capture capture = match.Groups["secret"] is { Success: true } group ? group : match;
        return (capture.Value, capture.Index, capture.Index + capture.Length);
    }

    private static bool IsSkipped(string path, string relativePath, SecretsAllowlist allowlist) =>
        BinaryExtensions.Contains(Path.GetExtension(path))
        || allowlist.AllowsPath(relativePath)
        || string.Equals(relativePath, SecretsAllowlist.FileName, StringComparison.Ordinal);

    /// <summary>The file's text; null for binary files and files that cannot be read (recorded in <paramref name="problems"/>).</summary>
    private static async Task<string?> TryReadTextAsync(string path, string relativePath, List<string> problems, CancellationToken ct)
    {
        try
        {
            return await ReadTextAsync(path, ct);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            problems.Add($"{relativePath}: {ex.Message}");
            return null;
        }
    }

    /// <summary>The rule's matches in the text; null when the rule cannot match or timed out (recorded in <paramref name="problems"/>).</summary>
    private static MatchCollection? MatchesOf(ISecretRule rule, string relativePath, string text, List<string> problems)
    {
        if (!rule.Keywords.Any(k => text.Contains(k, StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        try
        {
            var matches = rule.Pattern.Matches(text);
            _ = matches.Count; // Force evaluation inside the try so a timeout is caught here.
            return matches;
        }
        catch (RegexMatchTimeoutException)
        {
            problems.Add($"{relativePath}: rule {rule.Id} timed out; the file was only partly checked.");
            return null;
        }
    }

    /// <summary>
    /// Whether a match is reported: generic rules leave out text a specific rule already claimed, and placeholders
    /// and low-entropy values are not secrets.
    /// </summary>
    /// <remarks>A reported match claims its text, even when the same value was already reported.</remarks>
    private static bool Claim(ISecretRule rule, string secret, int start, int end, List<(int Start, int End)> claimed)
    {
        if ((rule.IsGeneric && claimed.Any(c => start < c.End && c.Start < end))
            || IsPlaceholder(secret, rule)
            || (rule.MinEntropy > 0 && Entropy.Shannon(secret) < rule.MinEntropy))
        {
            return false;
        }

        claimed.Add((start, end));
        return true;
    }

    /// <summary>A file's text as the rules see it.</summary>
    private sealed record ScannedText(string RelativePath, string Text, LineIndex Lines);

    private static (int Index, Finding Finding, bool InlineAllowed) Result(
        ISecretRule rule, ScannedText file, Match match, string secret, int start, int end)
    {
        var (relativePath, text, lines) = file;
        var line = lines.LineOf(start);
        var finding = new Finding
        {
            RuleId = rule.Id,
            Kind = FindingKind.Secret,
            IsSecurityHotspot = rule.IsSecurityHotspot,
            IsCodeSmell = rule.IsCodeSmell,
            Severity = rule.Severity,
            Message = Describe(rule, VariableName(text, match)),
            Location = new SourceLocation(relativePath, line, lines.LineOf(end)),
            Fingerprint = Fingerprint.Compute(rule.Id, relativePath, null, secret),
        };
        var inlineAllowed = lines.Text(text, line).Contains(SecretsAllowlist.InlineMarker, StringComparison.Ordinal);
        return (start, finding, inlineAllowed);
    }

    private static string Describe(ISecretRule rule, string? variable)
    {
        const string Advice = "Revoke it, remove it from the code and load it from a secret store or the environment.";
        return variable is not null
            ? $"{rule.Subject} assigned to '{variable}'. If it is a real credential: {char.ToLowerInvariant(Advice[0])}{Advice[1..]}"
            : $"{rule.Subject} found. {Advice}";
    }

    /// <summary>The "key" group plus the name characters right before it ("Db" + "Password").</summary>
    private static string? VariableName(string text, Match match)
    {
        var key = match.Groups["key"];
        if (!key.Success)
        {
            return null;
        }

        var start = key.Index;
        while (start > 0 && key.Index - start < 40 && (char.IsAsciiLetterOrDigit(text[start - 1]) || text[start - 1] is '_' or '.' or '-'))
        {
            start--;
        }

        return text[start..(key.Index + key.Length)];
    }

    private static bool IsPlaceholder(string secret, ISecretRule rule) =>
        PublicValues.Contains(secret)
        || PlaceholderValues.Contains(secret)
        || PlaceholderMarkers.Any(m => secret.Contains(m, StringComparison.OrdinalIgnoreCase))
        || rule.IsNotSecret(secret);

    /// <returns>The file's text, or null when it is binary or too large.</returns>
    private static async Task<string?> ReadTextAsync(string path, CancellationToken ct)
    {
        var info = new FileInfo(path);
        if (info.Length > MaxFileBytes)
        {
            return null;
        }

        var bytes = await File.ReadAllBytesAsync(path, ct);
        if (bytes.AsSpan(0, Math.Min(bytes.Length, 8000)).Contains((byte)0))
        {
            return null;
        }

        using var reader = new StreamReader(new MemoryStream(bytes), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return await reader.ReadToEndAsync(ct);
    }

    /// <summary>Maps character offsets to 1-based line numbers.</summary>
    private sealed class LineIndex
    {
        private readonly List<int> starts;

        private LineIndex(List<int> starts) => this.starts = starts;

        public static LineIndex Create(string text)
        {
            var starts = new List<int> { 0 };
            for (var i = 0; i < text.Length; i++)
            {
                if (text[i] == '\n')
                {
                    starts.Add(i + 1);
                }
            }

            return new LineIndex(starts);
        }

        public int LineOf(int offset)
        {
            var index = starts.BinarySearch(offset);
            return (index >= 0 ? index : ~index - 1) + 1;
        }

        public string Text(string text, int line)
        {
            var start = starts[line - 1];
            var end = line < starts.Count ? starts[line] : text.Length;
            return text[start..end];
        }
    }
}
