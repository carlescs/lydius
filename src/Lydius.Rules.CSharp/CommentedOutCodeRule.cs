using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Comments that hold C# statements instead of an explanation: version control remembers old code.
/// </summary>
[LydiusRule(
    "csharp/commented-out-code",
    FindingKind.Sast,
    "Commented-out code",
    Severity.Low,
    "Comments that hold C# statements instead of an explanation: version control remembers old code.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-125",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class CommentedOutCodeRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(root);
        var reported = -2;
        foreach (var trivia in root.DescendantTrivia().Where(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia) || t.IsKind(SyntaxKind.MultiLineCommentTrivia)))
        {
            ct.ThrowIfCancellationRequested();
            var line = trivia.GetLocation().GetLineSpan().StartLinePosition.Line;
            var text = trivia.ToString().TrimStart('/', '*', ' ').TrimEnd('/', '*', ' ', '\r', '\n');
            if (!trivia.ToString().StartsWith("////", StringComparison.Ordinal) && text.Split('\n').Any(LooksLikeCode))
            {
                if (line != reported + 1)
                {
                    yield return new RuleMatch(trivia.Token.Parent ?? root, "Remove this commented-out code; version control keeps it.", Span: trivia.Span);
                }

                reported = line;
            }
        }
    }

    /// <summary>A statement that ends in <c>;</c> and parses as an assignment, a call, a declaration or a jump.</summary>
    private static bool LooksLikeCode(string line)
    {
        line = line.Trim().TrimStart('*').Trim();
        if (!line.EndsWith(';') || line.Length < 6 || !line.Any(c => c is '(' or '=' ) && !line.StartsWith("return ", StringComparison.Ordinal))
        {
            return false;
        }

        var statement = SyntaxFactory.ParseStatement(line);
        return !statement.ContainsDiagnostics && statement.FullSpan.Length == line.Length
            && statement is ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax or InvocationExpressionSyntax or AwaitExpressionSyntax } or LocalDeclarationStatementSyntax or ReturnStatementSyntax;
    }
}
