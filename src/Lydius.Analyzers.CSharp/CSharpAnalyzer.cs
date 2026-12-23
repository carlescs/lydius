using Lydius.Analyzers.CSharp.Loading;
using Lydius.Analyzers.CSharp.Metrics;
using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Analysis;
using Lydius.Core.Contracts;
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
public sealed record CSharpResult(
    IReadOnlyList<Finding> Findings,
    LoadMode Mode,
    int ProjectCount,
    int FileCount,
    int Allowed,
    IReadOnlyList<string> Problems,
    UploadedArchitectureMetrics? ArchitectureMetrics = null);

/// <summary>Runs C# rules (<see cref="ICSharpRule"/>, shipped in plugins) on a project or solution loaded with Roslyn.</summary>
/// <param name="rules">The rules to run.</param>
/// <param name="solutionPath">Solution or project to load, relative to the workspace root. Null to discover.</param>
/// <param name="compilerDiagnostics">Whether the compiler's errors and warnings are findings too (ADR 0081).</param>
public sealed class CSharpAnalyzer(IReadOnlyList<ICSharpRule> rules, string? solutionPath = null, bool compilerDiagnostics = true) : IAnalyzer
{
    /// <summary>A comment containing this, on the finding's first line or the line above, suppresses it.</summary>
    public const string AllowMarker = "lydius:allow";

    /// <summary>The rule whose findings the CLI drops where the secrets analyzer reported the same line.</summary>
    public const string HardcodedCredentialRuleId = "csharp/hardcoded-credential";

    private readonly IReadOnlyList<ICSharpRule> rules = rules ?? throw new ArgumentNullException(nameof(rules));

    /// <summary>The rules this analyzer runs.</summary>
    public IReadOnlyList<ICSharpRule> Rules => rules;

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

        foreach (var (unit, tree, diagnostics) in loaded.Units.SelectMany(u => WithDiagnostics(u, ct)))
        {
            ct.ThrowIfCancellationRequested();
            var root = await tree.GetRootAsync(ct);
            if (IsGenerated(root))
            {
                continue;
            }

            files++;
            var text = await tree.GetTextAsync(ct);
            var path = workspace.GetRelativePath(tree.FilePath);
            var model = unit.Compilation.GetSemanticModel(tree);
            var fromRules = Analyze(path, root, model, ct).ToList();
            var fromCompiler = diagnostics
                .Select(d => (Diagnostic: d, Node: root.FindNode(d.Location.SourceSpan)))
                .Where(d => !CompilerFindings.IsReportedBy(fromRules, d.Diagnostic, d.Node))
                .Select(d => CompilerFindings.ToFinding(d.Diagnostic, path, EnclosingSymbol(d.Node, model, ct), ct));
            var unique = fromRules.Concat(fromCompiler)
                .Where(f => fingerprints.Add(f.Fingerprint.Value));
            foreach (var finding in unique)
            {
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

        var archMetrics = await CSharpArchitectureMetrics.ComputeAsync(loaded, workspace, IsGenerated, ct);

        return new CSharpResult(
            [.. findings.OrderBy(f => f.Location.FilePath, StringComparer.Ordinal).ThenBy(f => f.Location.StartLine)],
            loaded.Mode,
            loaded.ProjectCount,
            files,
            allowed,
            loaded.Problems,
            archMetrics);
    }

    /// <summary>The files of a unit, each with the compiler's errors and warnings in it when they are wanted and can be trusted.</summary>
    private IEnumerable<(AnalysisUnit Unit, SyntaxTree Tree, IEnumerable<Diagnostic> Diagnostics)> WithDiagnostics(AnalysisUnit unit, CancellationToken ct)
    {
        var diagnostics = compilerDiagnostics && unit.IsComplete ? CompilerFindings.Of(unit.Compilation, ct) : null;
        return unit.Trees.Select(t => (unit, t, diagnostics?[t] ?? []));
    }

    /// <summary>Runs the rules on one file. <paramref name="path"/> is relative to the workspace root.</summary>
    internal IEnumerable<Finding> Analyze(string path, SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var rule in rules)
        {
            var id = rule.Id;
            foreach (var match in rule.Analyze(root, model, ct))
            {
                var location = match.Span is { } exact ? Location.Create(match.Node.SyntaxTree, exact) : match.Node.GetLocation();
                var span = location.GetLineSpan();
                var text = match.Span is { } t ? match.Node.SyntaxTree.GetText(ct).ToString(t) : match.Node.ToString();
                var snippetSpan = match.SnippetNode?.GetLocation().GetLineSpan();
                yield return new Finding
                {
                    RuleId = id,
                    Kind = FindingKind.Sast,
                    IsSecurityHotspot = rule.IsSecurityHotspot,
                    IsCodeSmell = rule.IsCodeSmell,
                    Severity = match.Severity ?? rule.Severity,
                    Message = match.Message,
                    Location = new SourceLocation(path, span.StartLinePosition.Line + 1, span.EndLinePosition.Line + 1),
                    Fingerprint = Fingerprint.Compute(id, path, EnclosingSymbol(match.Node, model, ct), text),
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
