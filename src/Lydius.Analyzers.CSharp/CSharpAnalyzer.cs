using Lydius.Analyzers.CSharp.Loading;
using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Workspace = Lydius.Core.Analysis.Workspace;

namespace Lydius.Analyzers.CSharp;

/// <summary>The outcome of a C# scan.</summary>
/// <param name="ProjectCount">Projects MSBuild loaded (0 in source-only mode).</param>
/// <param name="FileCount">Source files analyzed.</param>
/// <param name="Allowed">Findings dropped by a <c>lydius:allow</c> comment.</param>
/// <param name="Problems">Loading issues, for warnings.</param>
public sealed record CSharpResult(IReadOnlyList<Finding> Findings, LoadMode Mode, int ProjectCount, int FileCount, int Allowed, IReadOnlyList<string> Problems);

/// <summary>Roslyn-based checks for C# code (see <see cref="Rules"/>).</summary>
/// <param name="solutionPath">Solution or project to load, relative to the workspace root. Null to discover.</param>
/// <param name="rules">The rules to run; <see cref="DefaultRules"/> when null.</param>
/// <param name="maxCyclomaticComplexity">The project's maximum for <see cref="CyclomaticComplexityRule"/>; null keeps the rule's own.</param>
public sealed class CSharpAnalyzer(string? solutionPath = null, IReadOnlyList<ICSharpRule>? rules = null, int? maxCyclomaticComplexity = null) : IAnalyzer
{
    /// <summary>A comment containing this, on the finding's first line or the line above, suppresses it.</summary>
    public const string AllowMarker = "lydius:allow";

    /// <summary>The rule whose findings the CLI drops where the secrets analyzer reported the same line.</summary>
    public const string HardcodedCredentialRuleId = "csharp/hardcoded-credential";

    public static IReadOnlyList<ICSharpRule> DefaultRules { get; } =
    [
        new SqlInjectionRule(),
        new HardcodedCredentialRule(),
        new WeakHashRule(),
        new InsecureDeserializationRule(),
        new TlsValidationRule(),
        new CommandInjectionRule(),
        new WeakCipherRule(),
        new XmlExternalEntityRule(),
        new InsecureRandomRule(),
        new JwtValidationRule(),
        new RegexDosRule(),
        new NullDereferenceRule(),
        new AsyncVoidRule(),
        new XssRule(),
        new CsrfDisabledRule(),
        new PathTraversalRule(),
        new CodeInjectionRule(),
        new UnrestrictedFileUploadRule(),
        new UnboundedStackallocRule(),
        new InputValidationDisabledRule(),
        new PermissiveCorsRule(),
        new SensitiveDataExposureRule(),
        new SsrfRule(),
        new RequestSizeLimitDisabledRule(),
        new InsecureTempFileRule(),
        new CyclomaticComplexityRule(),
        new NestedTernaryRule(),
        new SyncOverAsyncRule(),
        new UnobservedTaskRule(),
        new UndisposedLocalRule(),
        new UndisposedFieldRule(),
    ];

    private readonly IReadOnlyList<ICSharpRule> rules =
    [
        .. (rules ?? DefaultRules).Select(r => r is CyclomaticComplexityRule && maxCyclomaticComplexity is { } max ? new CyclomaticComplexityRule(max) : r),
    ];

    public string Id => "csharp";

    public async Task<IReadOnlyList<Finding>> AnalyzeAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct) =>
        (await ScanAsync(workspace, options, ct)).Findings;

    public async Task<CSharpResult> ScanAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(options);

        var loaded = await ProjectLoader.LoadAsync(workspace, options, solutionPath, ct);
        var findings = new List<Finding>();
        var fingerprints = new HashSet<string>(StringComparer.Ordinal);
        var files = 0;
        var allowed = 0;

        foreach (var unit in loaded.Units)
        {
            foreach (var tree in unit.Trees)
            {
                ct.ThrowIfCancellationRequested();
                var root = await tree.GetRootAsync(ct);
                if (IsGenerated(root))
                {
                    continue;
                }

                files++;
                var path = workspace.GetRelativePath(tree.FilePath);
                var text = await tree.GetTextAsync(ct);
                foreach (var finding in Analyze(path, root, unit.Compilation.GetSemanticModel(tree), ct))
                {
                    if (!fingerprints.Add(finding.Fingerprint.Value))
                    {
                        continue;
                    }

                    if (IsAllowed(text, finding.Location.StartLine ?? 1))
                    {
                        allowed++;
                    }
                    else
                    {
                        findings.Add(finding);
                    }
                }
            }
        }

        return new CSharpResult(
            [.. findings.OrderBy(f => f.Location.FilePath, StringComparer.Ordinal).ThenBy(f => f.Location.StartLine)],
            loaded.Mode,
            loaded.ProjectCount,
            files,
            allowed,
            loaded.Problems);
    }

    /// <summary>Runs the rules on one file. <paramref name="path"/> is relative to the workspace root.</summary>
    internal IEnumerable<Finding> Analyze(string path, SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var rule in rules)
        {
            foreach (var match in rule.Analyze(root, model, ct))
            {
                var span = match.Node.GetLocation().GetLineSpan();
                var snippetSpan = match.SnippetNode?.GetLocation().GetLineSpan();
                yield return new Finding
                {
                    RuleId = rule.Id,
                    Kind = FindingKind.Sast,
                    Severity = match.Severity ?? rule.Severity,
                    Message = match.Message,
                    Location = new SourceLocation(path, span.StartLinePosition.Line + 1, span.EndLinePosition.Line + 1),
                    Fingerprint = Fingerprint.Compute(rule.Id, path, EnclosingSymbol(match.Node, model, ct), match.Node.ToString()),
                    HelpUri = rule.HelpUri,
                    SnippetLines = snippetSpan is { } s ? new LineRange(s.StartLinePosition.Line + 1, s.EndLinePosition.Line + 1) : null,
                    Complexity = match.Complexity,
                };
            }
        }
    }

    private static bool IsAllowed(Microsoft.CodeAnalysis.Text.SourceText text, int line) =>
        Enumerable.Range(line - 2, 2)
            .Where(i => i >= 0 && i < text.Lines.Count)
            .Any(i => text.Lines[i].ToString().Contains("//", StringComparison.Ordinal)
                && text.Lines[i].ToString().Contains(AllowMarker, StringComparison.Ordinal));

    /// <summary>The member (or type) containing the node, e.g. <c>Shop.Orders.Find(string)</c>.</summary>
    private static string? EnclosingSymbol(SyntaxNode node, SemanticModel model, CancellationToken ct)
    {
        foreach (var ancestor in node.AncestorsAndSelf())
        {
            ISymbol? symbol = ancestor switch
            {
                BaseMethodDeclarationSyntax or BasePropertyDeclarationSyntax or BaseTypeDeclarationSyntax or LocalFunctionStatementSyntax
                    => model.GetDeclaredSymbol(ancestor, ct),
                BaseFieldDeclarationSyntax field => model.GetDeclaredSymbol(field.Declaration.Variables[0], ct),
                _ => null,
            };
            if (symbol is not null)
            {
                return symbol.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat);
            }
        }

        return null;
    }

    /// <summary>Files marked <c>&lt;auto-generated&gt;</c> (EF Core migrations, designers): their authors don't maintain them.</summary>
    private static bool IsGenerated(SyntaxNode root) =>
        root.GetLeadingTrivia().Any(t => t.ToString().Contains("<auto-generated", StringComparison.OrdinalIgnoreCase));
}
