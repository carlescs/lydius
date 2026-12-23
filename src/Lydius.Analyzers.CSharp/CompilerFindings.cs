using System.Collections.Frozen;
using System.Globalization;
using Lydius.Core.Findings;
using Lydius.Core.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Analyzers.CSharp;

/// <summary>
/// Turns the C# compiler's own errors and warnings into code issues (ADR 0080). The rule id is <c>compiler/</c> and the
/// compiler's id (<c>compiler/CS0168</c>); errors are <see cref="Severity.Medium"/> and warnings <see cref="Severity.Low"/>.
/// What the project configures (<c>NoWarn</c>, <c>WarningsAsErrors</c>, <c>.editorconfig</c>, <c>#pragma warning</c>) applies.
/// </summary>
internal static class CompilerFindings
{
    /// <summary>
    /// Lydius's rules that report the same problem as a compiler warning. Where both report a line, Lydius's finding stays:
    /// it explains more, and an issue that is already tracked keeps its fingerprint.
    /// </summary>
    private static readonly FrozenDictionary<string, string> SameProblem = new Dictionary<string, string>
    {
        ["CS0108"] = "csharp/hidden-base-method",
        ["CS0114"] = "csharp/hidden-base-method",
        ["CS0168"] = "csharp/unused-local",
        ["CS0169"] = "csharp/unused-private-member",
        ["CS0219"] = "csharp/unused-local",
        ["CS0414"] = "csharp/unused-private-member",
        ["CS0649"] = "csharp/unassigned-field",
        ["CS0659"] = "csharp/equals-without-gethashcode",
        ["CS1717"] = "csharp/self-assignment",
        ["CS4014"] = "csharp/unobserved-task",
        ["CS8602"] = "csharp/null-dereference",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>
    /// The errors and warnings of a compilation by file. Those without a place in the source (a missing reference, no entry
    /// point) are left out: an issue needs a file.
    /// </summary>
    public static ILookup<SyntaxTree, Diagnostic> Of(Compilation compilation, CancellationToken ct) =>
        compilation.GetDiagnostics(ct)
            .Where(d => d is { Severity: DiagnosticSeverity.Error or DiagnosticSeverity.Warning, IsSuppressed: false, Location.IsInSource: true })
            .ToLookup(d => d.Location.SourceTree!);

    /// <summary>
    /// Whether one of Lydius's <paramref name="findings"/>, all of the same file, already reports this problem: on the same
    /// line or, for what the compiler reports on a type's name, anywhere in that type.
    /// </summary>
    public static bool IsReportedBy(IEnumerable<Finding> findings, Diagnostic diagnostic, SyntaxNode node)
    {
        if (!SameProblem.TryGetValue(diagnostic.Id, out var rule))
        {
            return false;
        }

        var first = diagnostic.Location.GetLineSpan().StartLinePosition.Line + 1;
        var last = node is BaseTypeDeclarationSyntax ? node.GetLocation().GetLineSpan().EndLinePosition.Line + 1 : first;
        return findings.Any(f => f.RuleId == rule && f.Location.StartLine >= first && f.Location.StartLine <= last);
    }

    /// <param name="path">The file, relative to the workspace root.</param>
    /// <param name="symbol">The member containing the diagnostic.</param>
    public static Finding ToFinding(Diagnostic diagnostic, string path, string? symbol, CancellationToken ct)
    {
        var ruleId = RuleCatalog.CompilerRulePrefix + diagnostic.Id;
        var span = diagnostic.Location.GetLineSpan();
        var text = diagnostic.Location.SourceTree!.GetText(ct);
        // The code reported ("null", "x") is often too short to tell two problems of a member apart, so its line goes along.
        var code = $"{text.ToString(diagnostic.Location.SourceSpan)}\n{text.Lines[span.StartLinePosition.Line]}";
        return new Finding
        {
            RuleId = ruleId,
            Kind = FindingKind.Sast,
            Severity = diagnostic.Severity == DiagnosticSeverity.Error ? Severity.Medium : Severity.Low,
            Message = diagnostic.GetMessage(CultureInfo.InvariantCulture),
            Location = new SourceLocation(path, span.StartLinePosition.Line + 1, span.EndLinePosition.Line + 1),
            Fingerprint = Fingerprint.Compute(ruleId, path, symbol, code),
            HelpUri = HelpUriOf(diagnostic),
        };
    }

    /// <summary>The compiler's link, with its parentheses escaped: they would end a Markdown link in a merge request comment.</summary>
    private static Uri? HelpUriOf(Diagnostic diagnostic) =>
        Uri.TryCreate(
            diagnostic.Descriptor.HelpLinkUri.Replace("(", "%28", StringComparison.Ordinal).Replace(")", "%29", StringComparison.Ordinal),
            UriKind.Absolute,
            out var uri) && uri.Scheme is "http" or "https"
            ? uri
            : null;
}
