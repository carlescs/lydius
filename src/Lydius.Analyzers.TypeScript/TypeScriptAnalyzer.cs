using Lydius.Analyzers.TypeScript.Metrics;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;

namespace Lydius.Analyzers.TypeScript;

/// <summary>The outcome of a TypeScript/JavaScript scan.</summary>
/// <param name="FileCount">Files analyzed.</param>
/// <param name="Skipped">Files left out: declaration files, minified or bundled code, generated files and files over the size limit.</param>
/// <param name="Allowed">Findings dropped by a <c>lydius:allow</c> comment.</param>
/// <param name="Problems">Files that could not be read, for warnings.</param>
public sealed record TypeScriptResult(
    IReadOnlyList<Finding> Findings,
    int FileCount,
    int Skipped,
    int Allowed,
    IReadOnlyList<string> Problems,
    UploadedArchitectureMetrics? ArchitectureMetrics = null);

/// <summary>
/// Runs TypeScript/JavaScript rules (<see cref="ITypeScriptRule"/>, shipped in plugins) on every <c>.ts</c>, <c>.tsx</c>,
/// <c>.js</c>, <c>.jsx</c>, <c>.mjs</c>, <c>.cjs</c>, <c>.mts</c> and <c>.cts</c> file of the workspace, parsed with
/// tree-sitter (ADR 0043).
/// </summary>
/// <param name="rules">The rules to run.</param>
public sealed class TypeScriptAnalyzer(IReadOnlyList<ITypeScriptRule> rules) : IAnalyzer
{
    /// <summary>A comment containing this, on the finding's first line or the line above, suppresses it.</summary>
    public const string AllowMarker = SourceFiles.AllowMarker;

    /// <summary>The rule whose findings the CLI drops where the secrets analyzer reported the same line.</summary>
    public const string HardcodedCredentialRuleId = "typescript/hardcoded-credential";

    /// <summary>Bigger files are bundles or data, not code people maintain.</summary>
    public const int MaxFileBytes = SourceFiles.MaxFileBytes;

    private readonly IReadOnlyList<ITypeScriptRule> rules = rules ?? throw new ArgumentNullException(nameof(rules));

    /// <summary>The rules this analyzer runs.</summary>
    public IReadOnlyList<ITypeScriptRule> Rules => rules;

    public string Id => "typescript";

    public async Task<IReadOnlyList<Finding>> AnalyzeAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct) =>
        (await ScanAsync(workspace, options, ct)).Findings;

    public async Task<TypeScriptResult> ScanAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(options);

        var findings = new List<Finding>();
        var fingerprints = new HashSet<string>(StringComparer.Ordinal);
        var problems = new List<string>();
        var collector = new TsArchitectureCollector();
        int files = 0, skipped = 0, allowed = 0;

        foreach (var file in workspace.EnumerateFiles(options))
        {
            ct.ThrowIfCancellationRequested();
            if (TsSyntaxTree.DialectFor(file) is not { } dialect)
            {
                continue;
            }

            var path = workspace.GetRelativePath(file);
            if (IsSkippedName(path) || SourceFiles.IsTooLarge(file))
            {
                skipped++;
                continue;
            }

            var text = await SourceFiles.TryReadTextAsync(file, path, problems, ct);
            if (text is null)
            {
                continue;
            }

            if (SourceFiles.IsGeneratedOrMinified(text))
            {
                skipped++;
                continue;
            }

            files++;
            using var tree = TsSyntaxTree.Parse(text, dialect);
            collector.AddFile(path, tree, ct);
            if (rules.Count == 0)
            {
                continue;
            }

            allowed += SourceFiles.Keep(AnalyzeTree(path, tree, ct), text.Split('\n'), fingerprints, findings, "//", "/*");
        }

        return new TypeScriptResult(
            [.. findings.OrderBy(f => f.Location.FilePath, StringComparer.Ordinal).ThenBy(f => f.Location.StartLine)],
            files,
            skipped,
            allowed,
            problems,
            collector.Build());
    }

    /// <summary>Runs the rules on one file. <paramref name="path"/> is relative to the workspace root.</summary>
    internal List<Finding> Analyze(string path, string text, TsDialect dialect, CancellationToken ct)
    {
        // The tree is disposed here, so findings are built before this returns.
        using var tree = TsSyntaxTree.Parse(text, dialect);
        return AnalyzeTree(path, tree, ct);
    }

    private List<Finding> AnalyzeTree(string path, TsSyntaxTree tree, CancellationToken ct)
    {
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
    /// The function, method or class containing the node, as <c>Class.method</c> or <c>function</c>; null at the top
    /// level. Names only, so moving code within a file keeps its fingerprint.
    /// </summary>
    internal static string? EnclosingSymbol(TsNode node)
    {
        var names = node.Ancestors().Select(DeclaredName).OfType<string>().Reverse().ToList();
        return names.Count == 0 ? null : string.Join('.', names);
    }

    /// <summary>The name a node declares, when it is a class, function, method, namespace or a function given a name.</summary>
    private static string? DeclaredName(TsNode node) => node.Kind switch
    {
        "class_declaration" or "abstract_class_declaration" or "class" or "interface_declaration" or "function_declaration"
            or "generator_function_declaration" or "method_definition" or "public_field_definition" or "internal_module"
            => node.Field("name")?.Text,

        // const handler = () => …, const handler = function () { … }
        "variable_declarator" when IsFunction(node.Field("value")) => node.Field("name")?.Text,

        // { save: () => … } in object literals
        "pair" when IsFunction(node.Field("value")) => node.Field("key")?.Text,
        _ => null,
    };

    private static bool IsFunction(TsNode? node) => node?.Kind is "arrow_function" or "function_expression" or "function";

    /// <summary>Declaration files hold no code; minified files and bundles are built from sources scanned elsewhere.</summary>
    internal static bool IsSkippedName(string path)
    {
        var name = Path.GetFileName(path).ToLowerInvariant();
        return name.EndsWith(".d.ts", StringComparison.Ordinal) || name.EndsWith(".d.mts", StringComparison.Ordinal)
            || name.EndsWith(".d.cts", StringComparison.Ordinal) || SourceFiles.IsMinifiedOrBundledName(path);
    }
}
