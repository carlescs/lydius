using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>#pragma warning disable</c> and <c>[SuppressMessage]</c>, to find them all.
/// </summary>
[LydiusRule(
    "csharp/suppressed-warning",
    FindingKind.Sast,
    "Warning turned off",
    Severity.Info,
    "#pragma warning disable and [SuppressMessage], to find them all.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1309",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class SuppressedWarningRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(root);
        foreach (var pragma in root.DescendantNodes(descendIntoTrivia: true).OfType<PragmaWarningDirectiveTriviaSyntax>().Where(p => p.DisableOrRestoreKeyword.IsKind(SyntaxKind.DisableKeyword)))
        {
            yield return new RuleMatch(root, "Solve what the compiler warns about, or say why it is wrong here.", Span: pragma.Span);
        }

        foreach (var attribute in root.DescendantNodes().OfType<AttributeSyntax>().Where(a => Facts.AttributeName(a) is "SuppressMessage" or "UnconditionalSuppressMessage"))
        {
            yield return new RuleMatch(attribute, "Solve what the analyzer warns about, or say why it is wrong here.");
        }
    }
}
