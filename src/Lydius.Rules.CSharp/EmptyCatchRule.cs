using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>catch</c> blocks with nothing in them (CWE-390): the error disappears without a log line, a retry or a result
/// that says something failed, and the code after it runs as if all went well. A block holding a comment is not
/// reported (it says why ignoring is right), nor is a catch of <c>OperationCanceledException</c> or
/// <c>TaskCanceledException</c>, the usual way to end work on shutdown.
/// </summary>
[LydiusRule(
    "csharp/empty-catch",
    FindingKind.Sast,
    "Empty catch block",
    Severity.Low,
    "catch blocks with no statements and no comment, which hide errors.",
    HelpUri = "https://cwe.mitre.org/data/definitions/390.html",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class EmptyCatchRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var clause in root.DescendantNodes().OfType<CatchClauseSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (clause.Block.Statements.Count > 0 || HasComment(clause.Block) || IsCancellation(clause.Declaration))
            {
                continue;
            }

            var caught = clause.Declaration is { } declaration ? declaration.Type.ToString() : "every exception";
            yield return new RuleMatch(
                clause,
                $"This catch block ignores {caught} without a word, so failures go unnoticed and the code after it runs on bad state (CWE-390). Log the exception, handle it, or say in a comment why ignoring it is right.");
        }
    }

    private static bool HasComment(BlockSyntax block) =>
        block.OpenBraceToken.TrailingTrivia.Concat(block.CloseBraceToken.LeadingTrivia)
            .Any(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia) || t.IsKind(SyntaxKind.MultiLineCommentTrivia));

    private static bool IsCancellation(CatchDeclarationSyntax? declaration) =>
        declaration?.Type is { } type && (type is QualifiedNameSyntax q ? q.Right.Identifier.ValueText : type.ToString())
            is "OperationCanceledException" or "TaskCanceledException";
}
