using System.Text.RegularExpressions;
using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// SQL split over string literals joined with <c>+</c> where no space sits at the join (<c>"SELECT id FROM users" +
/// "WHERE id = @id"</c> gives <c>usersWHERE</c>): the query fails, or worse, means something else. Only concatenations
/// whose first literal starts with an SQL keyword are checked, and only joins of two literals with word characters on
/// both sides.
/// </summary>
[LydiusRule(
    "csharp/sql-missing-whitespace",
    FindingKind.Sast,
    "SQL keywords run together",
    Severity.Medium,
    "SQL built from string literals joined with + without a space between them.",
    HelpUri = "https://learn.microsoft.com/sql/t-sql/language-elements/transact-sql-syntax-conventions-transact-sql",
    Group = "Reliability")]
public sealed partial class SqlMissingWhitespaceRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var concatenation in root.DescendantNodes().OfType<BinaryExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (!concatenation.IsKind(SyntaxKind.AddExpression) || concatenation.Parent is BinaryExpressionSyntax parent && parent.IsKind(SyntaxKind.AddExpression))
            {
                continue; // look at whole chains only
            }

            var parts = new List<ExpressionSyntax>();
            Flatten(concatenation, parts);
            if (parts.Count < 2 || Text(parts[0]) is not { } first || !SqlStart().IsMatch(first))
            {
                continue;
            }

            for (var i = 0; i + 1 < parts.Count; i++)
            {
                if (Text(parts[i]) is { Length: > 0 } left && Text(parts[i + 1]) is { Length: > 0 } right
                    && IsWord(left[^1]) && IsWord(right[0]))
                {
                    yield return new RuleMatch(
                        parts[i + 1],
                        $"No space separates '{Tail(left)}' from '{Head(right)}' when these literals are joined, so the SQL reads '{Tail(left)}{Head(right)}'. Add a space at the end of the first literal or the start of the second.");
                }
            }
        }
    }

    private static void Flatten(ExpressionSyntax expression, List<ExpressionSyntax> parts)
    {
        expression = Expressions.Unwrap(expression);
        if (expression is BinaryExpressionSyntax binary && binary.IsKind(SyntaxKind.AddExpression))
        {
            Flatten(binary.Left, parts);
            Flatten(binary.Right, parts);
        }
        else
        {
            parts.Add(expression);
        }
    }

    private static string? Text(ExpressionSyntax expression) =>
        expression is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.StringLiteralExpression) ? literal.Token.ValueText : null;

    private static bool IsWord(char c) => char.IsLetterOrDigit(c) || c is '_' or '*' or '@';

    private static string Tail(string text) => WordAtEnd().Match(text).Value;

    private static string Head(string text) => WordAtStart().Match(text).Value;

    [GeneratedRegex(@"^\s*(SELECT|INSERT|UPDATE|DELETE|MERGE|WITH|CREATE|ALTER|DROP|TRUNCATE|EXEC|EXECUTE)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex SqlStart();

    [GeneratedRegex(@"[\w*@]+$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex WordAtEnd();

    [GeneratedRegex(@"^[\w*@]+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex WordAtStart();
}
