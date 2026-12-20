using System.Text.RegularExpressions;
using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Comments that mark unfinished work (CWE-546): a line of a <c>//</c> or <c>/* */</c> comment that starts with the
/// upper-case tag TODO, FIXME or HACK. Such notes are easy to forget, and the work they describe belongs in an issue.
/// The tag must open the line (after the comment's own slashes and asterisks), so comments that only mention the word
/// are not reported, nor are XML documentation comments.
/// </summary>
[LydiusRule(
    "csharp/todo-comment",
    FindingKind.Sast,
    "TODO comment",
    Severity.Info,
    "Comments starting with TODO, FIXME or HACK, which mark unfinished work.",
    HelpUri = "https://cwe.mitre.org/data/definitions/546.html",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed partial class TodoCommentRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var trivia in root.DescendantTrivia())
        {
            ct.ThrowIfCancellationRequested();
            if (!trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) && !trivia.IsKind(SyntaxKind.MultiLineCommentTrivia))
            {
                continue;
            }

            if (Tag().Match(trivia.ToString()) is { Success: true } tag)
            {
                yield return new RuleMatch(
                    trivia.Token.Parent ?? root,
                    $"This {tag.Groups["tag"].Value} comment marks unfinished work, which is easily forgotten (CWE-546). Finish it, or track it in an issue and remove the comment.",
                    Span: trivia.Span);
            }
        }
    }

    [GeneratedRegex(@"^[\s/*]*(?<tag>TODO|FIXME|HACK)(?![\p{L}\p{N}_])", RegexOptions.Multiline | RegexOptions.CultureInvariant, 1000)]
    private static partial Regex Tag();
}
