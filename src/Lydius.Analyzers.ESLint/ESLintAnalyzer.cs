using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Core.Rules;

namespace Lydius.Analyzers.ESLint;

/// <summary>One ESLint report that was read.</summary>
/// <param name="Path">The report, relative to the repository root when inside it.</param>
/// <param name="Files">Files of the report matched to repository files.</param>
/// <param name="Unmatched">Files of the report with messages that matched no repository file (or were excluded).</param>
public sealed record ESLintReportRead(string Path, int Files, int Unmatched);

/// <summary>The outcome of reading ESLint reports.</summary>
/// <param name="Reports">The reports that were read.</param>
/// <param name="ParseErrors">Files ESLint could not parse, so did not lint (its fatal messages).</param>
/// <param name="Problems">Reports or files that could not be read, and why, for warnings.</param>
public sealed record ESLintResult(IReadOnlyList<Finding> Findings, IReadOnlyList<ESLintReportRead> Reports, int ParseErrors, IReadOnlyList<string> Problems);

/// <summary>
/// Turns the reports ESLint wrote (<c>eslint --format json</c> or <c>json-with-metadata</c>) into findings (ADR 0064):
/// Lydius does not run ESLint, the build does, with the project's own configuration and plugins. Each message becomes a
/// code issue whose rule id is <c>eslint/</c> and ESLint's rule id; errors are <see cref="Severity.Medium"/> and warnings
/// <see cref="Severity.Low"/>. Files outside the repository, excluded or git-ignored are left out.
/// </summary>
/// <param name="reports">The reports, absolute paths.</param>
public sealed class ESLintAnalyzer(IReadOnlyList<string> reports) : IAnalyzer
{
    /// <summary>Report names looked for when no report is named: what the ESLint docs and CI templates usually write.</summary>
    public static IReadOnlySet<string> WellKnownNames { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "eslint-report.json",
        "eslint-results.json",
    };

    /// <summary>Lines of a finding that go into its fingerprint at most.</summary>
    internal const int MaxFingerprintLines = 20;

    private readonly IReadOnlyList<string> reports = reports ?? throw new ArgumentNullException(nameof(reports));

    public string Id => "eslint";

    public async Task<IReadOnlyList<Finding>> AnalyzeAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct) =>
        (await ScanAsync(workspace, options, ct)).Findings;

    public async Task<ESLintResult> ScanAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(options);
        if (reports.Count == 0)
        {
            return new ESLintResult([], [], 0, []);
        }

        var repositoryFiles = await Task.Run(() => workspace.EnumerateFiles(options).Select(workspace.GetRelativePath).ToList(), ct);
        var scan = new Scan(workspace, new ReportPathResolver(workspace.RootPath, repositoryFiles));
        foreach (var report in reports)
        {
            ct.ThrowIfCancellationRequested();
            await scan.ReadReportAsync(report, ct);
        }

        return new ESLintResult(scan.Findings, scan.Reports, scan.ParseErrors, scan.Problems);
    }

    /// <summary>What the reports read so far add up to; a message seen in two reports counts once.</summary>
    private sealed class Scan(Workspace workspace, ReportPathResolver resolver)
    {
        private readonly HashSet<(string Fingerprint, int? Line, int? Column)> seen = [];
        private readonly Dictionary<string, string[]?> sources = new(StringComparer.Ordinal);

        public List<Finding> Findings { get; } = [];

        public List<ESLintReportRead> Reports { get; } = [];

        public List<string> Problems { get; } = [];

        public int ParseErrors { get; private set; }

        public async Task ReadReportAsync(string report, CancellationToken ct)
        {
            var shownPath = ShownPath(workspace, report);
            ESLintReport parsed;
            try
            {
                await using var stream = File.OpenRead(report);
                parsed = await ESLintReport.ReadAsync(stream, ct);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ESLintReportException)
            {
                Problems.Add($"{shownPath}: {ex.Message}");
                return;
            }

            var directory = Path.GetDirectoryName(Path.GetFullPath(report)) ?? workspace.RootPath;
            int matched = 0, unmatched = 0;
            foreach (var file in parsed.Results.Where(r => r.Messages.Count > 0))
            {
                if (resolver.Resolve(file.FilePath, directory, []) is not { } path)
                {
                    unmatched++;
                    continue;
                }

                matched++;
                AddMessages(path, file.Messages, await LinesOfAsync(path, ct), parsed.RulesMeta);
            }

            Reports.Add(new ESLintReportRead(shownPath, matched, unmatched));
        }

        private void AddMessages(
            string path, IReadOnlyList<ESLintMessage> messages, string[]? lines, IReadOnlyDictionary<string, ESLintRuleMeta> rulesMeta)
        {
            foreach (var message in messages)
            {
                if (message.Fatal || string.IsNullOrWhiteSpace(message.RuleId))
                {
                    ParseErrors++;
                    continue;
                }

                var finding = ToFinding(path, message, lines, rulesMeta);
                if (seen.Add((finding.Fingerprint.Value, message.Line, message.Column)))
                {
                    Findings.Add(finding);
                }
            }
        }

        private async Task<string[]?> LinesOfAsync(string path, CancellationToken ct)
        {
            if (!sources.TryGetValue(path, out var lines))
            {
                lines = sources[path] = await ReadLinesAsync(workspace, path, Problems, ct);
            }

            return lines;
        }
    }

    /// <summary>The Lydius rule id of an ESLint rule.</summary>
    public static string RuleIdFor(string eslintRuleId) => RuleCatalog.ESLintRulePrefix + eslintRuleId.Trim();

    /// <summary>
    /// The rule's documentation: the link the report gives (<c>json-with-metadata</c>), else the page of a core ESLint or
    /// typescript-eslint rule; null for other plugins' rules. Only http(s) links are kept.
    /// </summary>
    internal static Uri? HelpUriFor(string eslintRuleId, IReadOnlyDictionary<string, ESLintRuleMeta> rulesMeta)
    {
        if (rulesMeta.TryGetValue(eslintRuleId, out var meta) && Uri.TryCreate(meta.DocsUrl, UriKind.Absolute, out var docs)
            && docs.Scheme is "http" or "https" && docs.AbsoluteUri.Length <= 2000)
        {
            return docs;
        }

        const string TypeScriptESLint = "@typescript-eslint/";
        if (eslintRuleId.StartsWith(TypeScriptESLint, StringComparison.Ordinal) && eslintRuleId.IndexOf('/', TypeScriptESLint.Length) < 0)
        {
            return new Uri($"https://typescript-eslint.io/rules/{Uri.EscapeDataString(eslintRuleId[TypeScriptESLint.Length..])}");
        }

        return eslintRuleId.Contains('/', StringComparison.Ordinal)
            ? null
            : new Uri($"https://eslint.org/docs/latest/rules/{Uri.EscapeDataString(eslintRuleId)}");
    }

    internal static Severity SeverityFor(int eslintSeverity) => eslintSeverity >= 2 ? Severity.Medium : Severity.Low;

    /// <summary>
    /// The finding of one message. Its fingerprint takes the reported lines' code (never their numbers): the message alone
    /// would merge two unused variables of the same name, and the column range alone ("x") too.
    /// </summary>
    internal static Finding ToFinding(string path, ESLintMessage message, string[]? lines, IReadOnlyDictionary<string, ESLintRuleMeta> rulesMeta)
    {
        var eslintRuleId = message.RuleId!.Trim();
        var ruleId = RuleIdFor(eslintRuleId);
        int? start = message.Line is > 0 ? message.Line : null;
        int? end = start is { } s && message.EndLine is { } e && e > s ? e : null;
        var text = message.Message is { Length: > 0 } m ? m.Trim() : eslintRuleId;
        return new Finding
        {
            RuleId = ruleId,
            Kind = FindingKind.Sast,
            Severity = SeverityFor(message.Severity),
            Message = text,
            Location = new SourceLocation(path, start, end ?? start),
            Fingerprint = Fingerprint.Compute(ruleId, path, null, CodeAt(lines, start, end) ?? text),
            HelpUri = HelpUriFor(eslintRuleId, rulesMeta),
        };
    }

    /// <summary>The lines a message spans, at most <see cref="MaxFingerprintLines"/>; null without a line or the file.</summary>
    private static string? CodeAt(string[]? lines, int? start, int? end)
    {
        if (lines is null || start is not { } first || first > lines.Length)
        {
            return null;
        }

        var last = Math.Min(Math.Min(end ?? first, lines.Length), first + MaxFingerprintLines - 1);
        var code = string.Join('\n', lines[(first - 1)..last]);
        return string.IsNullOrWhiteSpace(code) ? null : code;
    }

    private static async Task<string[]?> ReadLinesAsync(Workspace workspace, string path, List<string> problems, CancellationToken ct)
    {
        var file = Path.Combine(workspace.RootPath, path);
        if (SourceFiles.IsTooLarge(file))
        {
            return null;
        }

        var text = await SourceFiles.TryReadTextAsync(file, path, problems, ct);
        return text?.ReplaceLineEndings("\n").Split('\n');
    }

    private static string ShownPath(Workspace workspace, string report)
    {
        var relative = workspace.GetRelativePath(Path.GetFullPath(report));
        return relative.StartsWith("../", StringComparison.Ordinal) ? report : relative;
    }

}
