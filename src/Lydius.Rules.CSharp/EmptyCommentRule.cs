using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Comments without text, other than the blank lines of a longer comment.
/// </summary>
[LydiusRule(
    "csharp/empty-comment",
    FindingKind.Sast,
    "Empty comment",
    Severity.Info,
    "Comments without text, other than the blank lines of a longer comment.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4663",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class EmptyCommentRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(root);
        foreach (var token in root.DescendantTokens(descendIntoTrivia: false))
        {
            ct.ThrowIfCancellationRequested();
            var comments = token.LeadingTrivia.Concat(token.TrailingTrivia).Where(t => t.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia).ToList();
            if (comments.Count > 0 && comments.All(c => c.ToString().Trim('/', '*', ' ', '\t', '\r', '\n').Length == 0) && !comments.Any(c => c.ToString().Length > 8))
            {
                yield return new RuleMatch(token.Parent ?? root, "This comment says nothing. Remove it.", Span: comments[0].Span);
            }
        }
    }
}
