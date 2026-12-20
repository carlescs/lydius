using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;

namespace Lydius.Analyzers.Java;

/// <summary>The outcome of a Java scan.</summary>
/// <param name="FileCount">Files analyzed.</param>
/// <param name="Skipped">Files left out: generated files and files over the size limit.</param>
/// <param name="Allowed">Findings dropped by a <c>lydius:allow</c> comment.</param>
/// <param name="Problems">Files that could not be read, for warnings.</param>
public sealed record JavaResult(IReadOnlyList<Finding> Findings, int FileCount, int Skipped, int Allowed, IReadOnlyList<string> Problems);

/// <summary>
/// Runs Java rules (<see cref="IJavaRule"/>, shipped in plugins) on every <c>.java</c> file of the workspace, parsed
/// with tree-sitter (ADR 0073).
/// </summary>
/// <param name="rules">The rules to run.</param>
public sealed class JavaAnalyzer(IReadOnlyList<IJavaRule> rules) : IAnalyzer
{
    /// <summary>A comment containing this, on the finding's first line or the line above, suppresses it.</summary>
    public const string AllowMarker = SourceFiles.AllowMarker;

    /// <summary>The rule whose findings the CLI drops where the secrets analyzer reported the same line.</summary>
    public const string HardcodedCredentialRuleId = "java/hardcoded-credential";

    private readonly IReadOnlyList<IJavaRule> rules = rules ?? throw new ArgumentNullException(nameof(rules));

    /// <summary>The rules this analyzer runs.</summary>
    public IReadOnlyList<IJavaRule> Rules => rules;

    public string Id => "java";

    public async Task<IReadOnlyList<Finding>> AnalyzeAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct) =>
        (await ScanAsync(workspace, options, ct)).Findings;

    public async Task<JavaResult> ScanAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct)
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
            if (!JavaSyntaxTree.IsJavaFile(file))
            {
                continue;
            }

            var path = workspace.GetRelativePath(file);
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

        return new JavaResult(
            [.. findings.OrderBy(f => f.Location.FilePath, StringComparer.Ordinal).ThenBy(f => f.Location.StartLine)],
            files,
            skipped,
            allowed,
            problems);
    }

    /// <summary>Runs the rules on one file. <paramref name="path"/> is relative to the workspace root.</summary>
    internal List<Finding> Analyze(string path, string text, CancellationToken ct)
    {
        // The tree is disposed here, so findings are built before this returns.
        using var tree = JavaSyntaxTree.Parse(text);
        var findings = new List<Finding>();
        foreach (var rule in rules)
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
    /// The types and method containing the node, as <c>Outer.Inner.method</c>; null at the top level. Names only, so
    /// moving code within a file keeps its fingerprint. Overloads share a name.
    /// </summary>
    internal static string? EnclosingSymbol(JavaNode node)
    {
        var names = node.Ancestors().Select(DeclaredName).OfType<string>().Reverse().ToList();
        return names.Count == 0 ? null : string.Join('.', names);
    }

    private static string? DeclaredName(JavaNode node) => node.Kind switch
    {
        "class_declaration" or "interface_declaration" or "enum_declaration" or "record_declaration" or "annotation_type_declaration"
            or "method_declaration" or "constructor_declaration" or "compact_constructor_declaration" => node.Field("name")?.Text,

        // HostnameVerifier verifier = (host, session) -> true;
        "variable_declarator" when node.Field("value") is { Kind: "lambda_expression" } => node.Field("name")?.Text,
        _ => null,
    };

    /// <summary>
    /// Code written by annotation processors and generators (<c>@Generated</c>, javax or jakarta, and
    /// "DO NOT EDIT" headers such as protoc's): fixed by changing its source, not the file.
    /// </summary>
    internal static bool IsGenerated(string text)
    {
        var head = text.AsSpan(0, Math.Min(text.Length, 2000));
        return head.Contains("@Generated", StringComparison.Ordinal) || head.Contains("@javax.annotation.Generated", StringComparison.Ordinal)
            || head.Contains("@jakarta.annotation.Generated", StringComparison.Ordinal)
            || head.Contains("DO NOT EDIT", StringComparison.Ordinal);
    }
}
