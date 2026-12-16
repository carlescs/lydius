using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Exceptions dropped without a word (CWE-390): <c>catch</c> blocks with nothing in them. The failure disappears and
/// the code after it runs as if all went well. A block holding a comment is not reported: it says why ignoring is
/// right; neither is one whose exception is named <c>ignored</c>, <c>ignore</c> or <c>expected</c>, the convention
/// for saying the same.
/// </summary>
[LydiusRule(
    "java/empty-catch",
    FindingKind.Sast,
    "Empty catch block",
    Severity.Low,
    "catch blocks with nothing in them, not even a comment, which hide exceptions.",
    HelpUri = "https://cwe.mitre.org/data/definitions/390.html",
    Group = "Reliability")]
public sealed class EmptyCatchRule : IJavaRule
{
    private static readonly HashSet<string> IgnoredNames = new(StringComparer.OrdinalIgnoreCase) { "ignored", "ignore", "expected", "_" };

    public IEnumerable<JavaRuleMatch> Analyze(JavaSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var clause in tree.Root.Descendants("catch_clause"))
        {
            ct.ThrowIfCancellationRequested();
            if (clause.Field("body") is not { } body || body.NamedChildren.Any())
            {
                continue;
            }

            var parameter = clause.NamedChildren.FirstOrDefault(c => c.Kind == "catch_formal_parameter");
            if (parameter?.Field("name")?.Text is { } name && IgnoredNames.Contains(name))
            {
                continue;
            }

            yield return new JavaRuleMatch(
                clause,
                "This catch block ignores the exception without a word, so failures go unnoticed and the code after it runs on bad state (CWE-390). Log or handle the exception, or say in a comment why ignoring it is right.");
        }
    }
}
