using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;

namespace Lydius.Analyzers.TypeScript;

/// <summary>The outcome of a TypeScript/JavaScript scan.</summary>
/// <param name="FileCount">Files analyzed.</param>
/// <param name="Skipped">Files left out: declaration files, minified or bundled code, generated files and files over the size limit.</param>
/// <param name="Allowed">Findings dropped by a <c>lydius:allow</c> comment.</param>
/// <param name="Problems">Files that could not be read, for warnings.</param>
public sealed record TypeScriptResult(IReadOnlyList<Finding> Findings, int FileCount, int Skipped, int Allowed, IReadOnlyList<string> Problems);

/// <summary>
/// Runs TypeScript/JavaScript rules (<see cref="ITypeScriptRule"/>, shipped in plugins) on every <c>.ts</c>, <c>.tsx</c>,
/// <c>.js</c>, <c>.jsx</c>, <c>.mjs</c>, <c>.cjs</c>, <c>.mts</c> and <c>.cts</c> file of the workspace, parsed with
/// tree-sitter (ADR 0043).
/// </summary>
/// <param name="rules">The rules to run.</param>
public sealed class TypeScriptAnalyzer(IReadOnlyList<ITypeScriptRule> rules) : IAnalyzer
{
    /// <summary>A comment containing this, on the finding's first line or the line above, suppresses it.</summary>
    public const string AllowMarker = "lydius:allow";

    /// <summary>The rule whose findings the CLI drops where the secrets analyzer reported the same line.</summary>
    public const string HardcodedCredentialRuleId = "typescript/hardcoded-credential";

    /// <summary>Bigger files are bundles or data, not code people maintain.</summary>
    public const int MaxFileBytes = 1024 * 1024;

    /// <summary>A line this long means minified or generated code.</summary>
    private const int MaxLineLength = 1000;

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
        int files = 0, skipped = 0, allowed = 0;

        foreach (var file in workspace.EnumerateFiles(options))
        {
            ct.ThrowIfCancellationRequested();
            if (TsSyntaxTree.DialectFor(file) is not { } dialect)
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

            files++;
            if (rules.Count == 0)
            {
                continue;
            }

            allowed += Keep(Analyze(path, text, dialect, ct), text.Split('\n'), fingerprints, findings);
        }

        return new TypeScriptResult(
            [.. findings.OrderBy(f => f.Location.FilePath, StringComparer.Ordinal).ThenBy(f => f.Location.StartLine)],
            files,
            skipped,
            allowed,
            problems);
    }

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

    /// <summary>Runs the rules on one file. <paramref name="path"/> is relative to the workspace root.</summary>
    internal List<Finding> Analyze(string path, string text, TsDialect dialect, CancellationToken ct)
    {
        // The tree is disposed here, so findings are built before this returns.
        using var tree = TsSyntaxTree.Parse(text, dialect);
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
            || name.EndsWith(".d.cts", StringComparison.Ordinal) || name.Contains(".min.", StringComparison.Ordinal)
            || name.Contains(".bundle.", StringComparison.Ordinal);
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

    private static bool IsAllowed(string[] lines, int line) =>
        Enumerable.Range(line - 2, 2)
            .Where(i => i >= 0 && i < lines.Length)
            .Any(i => lines[i].Contains("//", StringComparison.Ordinal) && lines[i].Contains(AllowMarker, StringComparison.Ordinal)
                || lines[i].Contains("/*", StringComparison.Ordinal) && lines[i].Contains(AllowMarker, StringComparison.Ordinal));
}
