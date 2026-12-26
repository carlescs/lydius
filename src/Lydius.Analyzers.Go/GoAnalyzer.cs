using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;

namespace Lydius.Analyzers.Go;

/// <summary>The outcome of a Go scan.</summary>
/// <param name="FileCount">Files analyzed.</param>
/// <param name="Skipped">Files left out: generated files and files over the size limit.</param>
/// <param name="Allowed">Findings dropped by a <c>lydius:allow</c> comment.</param>
/// <param name="Problems">Files that could not be read, for warnings.</param>
public sealed record GoResult(IReadOnlyList<Finding> Findings, int FileCount, int Skipped, int Allowed, IReadOnlyList<string> Problems);

/// <summary>
/// Runs Go rules (<see cref="IGoRule"/>, shipped in plugins) on every <c>.go</c> file of the workspace, parsed
/// with tree-sitter (ADR 0088). Test files get only the rules that include them (<see cref="IGoRule.IncludesTests"/>), and
/// vendored packages (<c>vendor/</c>) are other people's code.
/// </summary>
/// <param name="rules">The rules to run.</param>
public sealed class GoAnalyzer(IReadOnlyList<IGoRule> rules) : IAnalyzer
{
    /// <summary>A comment containing this, on the finding's first line or the line above, suppresses it.</summary>
    public const string AllowMarker = SourceFiles.AllowMarker;

    /// <summary>The rule whose findings the CLI drops where the secrets analyzer reported the same line.</summary>
    public const string HardcodedCredentialRuleId = "go/hardcoded-credential";

    private readonly IReadOnlyList<IGoRule> rules = rules ?? throw new ArgumentNullException(nameof(rules));

    /// <summary>The rules this analyzer runs.</summary>
    public IReadOnlyList<IGoRule> Rules => rules;

    public string Id => "go";

    public async Task<IReadOnlyList<Finding>> AnalyzeAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct) =>
        (await ScanAsync(workspace, options, ct)).Findings;

    public async Task<GoResult> ScanAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(options);

        var findings = new List<Finding>();
        var fingerprints = new HashSet<string>(StringComparer.Ordinal);
        var problems = new List<string>();
        int files = 0, skipped = 0, allowed = 0;

        foreach (var file in workspace.EnumerateFiles(options))
        {
            ct.ThrowIfCancellationRequested();
            if (!GoSyntaxTree.IsGoFile(file))
            {
                continue;
            }

            var path = workspace.GetRelativePath(file);
            if (IsVendored(path))
            {
                continue;
            }

            if (SourceFiles.IsTooLarge(file))
            {
                skipped++;
                continue;
            }

            var text = await SourceFiles.TryReadTextAsync(file, path, problems, ct);
            if (text is null)
            {
                continue;
            }

            if (SourceFiles.IsGeneratedOrMinified(text) || IsGenerated(text))
            {
                skipped++;
                continue;
            }

            files++;
            if (rules.Count == 0)
            {
                continue;
            }

            allowed += SourceFiles.Keep(Analyze(path, text, ct), text.Split('\n'), fingerprints, findings, "//", "/*");
        }

        return new GoResult(
            [.. findings.OrderBy(f => f.Location.FilePath, StringComparer.Ordinal).ThenBy(f => f.Location.StartLine)],
            files,
            skipped,
            allowed,
            problems);
    }

    /// <summary>Whether a file is in a <c>vendor</c> folder, where <c>go mod vendor</c> copies dependencies.</summary>
    internal static bool IsVendored(string path) => path.Contains("/vendor/", StringComparison.Ordinal) || path.StartsWith("vendor/", StringComparison.Ordinal);

    /// <summary>Runs the rules on one file. <paramref name="path"/> is relative to the workspace root.</summary>
    internal List<Finding> Analyze(string path, string text, CancellationToken ct)
    {
        // The tree is disposed here, so findings are built before this returns.
        using var tree = GoSyntaxTree.Parse(text, path);
        var findings = new List<Finding>();
        foreach (var rule in rules.Where(r => r.IncludesTests || !tree.IsTest))
        {
            var id = rule.Id;
            foreach (var match in rule.Analyze(tree, ct))
            {
                findings.Add(new Finding
                {
                    RuleId = id,
                    Kind = FindingKind.Sast,
                    IsSecurityHotspot = rule.IsSecurityHotspot,
                    IsCodeSmell = rule.IsCodeSmell,
                    Severity = match.Severity ?? rule.Severity,
                    Message = match.Message,
                    Location = new SourceLocation(path, match.Node.StartLine, match.Node.EndLine),
                    Fingerprint = Fingerprint.Compute(id, path, EnclosingSymbol(match.Node), match.Node.Text),
                    HelpUri = rule.HelpUri,
                    SnippetLines = match.SnippetNode is { } s ? new LineRange(s.StartLine, s.EndLine) : null,
                });
            }
        }

        return findings;
    }

    /// <summary>
    /// The function containing the node, a method with its type (<c>Server.Start</c>), or the type, variable or constant
    /// declared around it; null at the top level. Names only, so moving code within a file keeps its fingerprint.
    /// </summary>
    internal static string? EnclosingSymbol(GoNode node)
    {
        var names = node.Ancestors().Select(DeclaredName).OfType<string>().Reverse().ToList();
        return names.Count == 0 ? null : string.Join('.', names);
    }

    private static string? DeclaredName(GoNode node) => node.Kind switch
    {
        "method_declaration" => $"{ReceiverType(node)}.{node.Field("name")?.Text}",
        "function_declaration" or "type_spec" => node.Field("name")?.Text,
        "var_spec" when node.Field("value")?.NamedChildren.FirstOrDefault()?.Kind == "func_literal" => node.Field("name")?.Text,
        _ => null,
    };

    /// <summary><c>Server</c> for <c>func (s *Server)</c>, and for <c>func (s *Server[T])</c>.</summary>
    private static string? ReceiverType(GoNode method) => method.Field("receiver")?.Descendants("type_identifier").FirstOrDefault()?.Text;

    /// <summary>
    /// Go's own marker, a line <c>// Code generated … DO NOT EDIT.</c> before the package clause (protoc-gen-go, mockgen,
    /// stringer…): fixed by changing its source, not the file.
    /// </summary>
    internal static bool IsGenerated(string text)
    {
        foreach (var line in text.AsSpan().EnumerateLines())
        {
            if (line.StartsWith("package ", StringComparison.Ordinal))
            {
                return false;
            }

            if (line.StartsWith("// Code generated ", StringComparison.Ordinal) && line.TrimEnd().EndsWith("DO NOT EDIT.", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
