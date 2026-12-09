using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Errors dropped without a word (CWE-390): <c>catch</c> blocks with nothing in them, and promise handlers with an
/// empty body (<c>.catch(() =&gt; {})</c>, <c>.catch(function () {})</c>). The failure disappears and the code after it
/// runs as if all went well. A block holding a comment is not reported: it says why ignoring is right. Neither are
/// handlers that return a value (<c>.catch(() =&gt; undefined)</c>, <c>.catch(() =&gt; fallback)</c>): writing the value
/// out is a deliberate choice.
/// </summary>
[LydiusRule(
    "typescript/empty-catch",
    FindingKind.Sast,
    "Empty catch block",
    Severity.Low,
    "catch blocks and promise .catch(() => {}) handlers with nothing in them, not even a comment, which hide errors.",
    HelpUri = "https://cwe.mitre.org/data/definitions/390.html",
    Group = "Reliability")]
public sealed class EmptyCatchRule : ITypeScriptRule
{
    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var node in tree.Root.Descendants())
        {
            ct.ThrowIfCancellationRequested();
            if (node.Kind == "catch_clause" && node.Field("body") is { } body && !body.NamedChildren.Any())
            {
                yield return new TsRuleMatch(
                    node,
                    "This catch block ignores the error without a word, so failures go unnoticed and the code after it runs on bad state (CWE-390). Log or handle the error, or say in a comment why ignoring it is right.");
            }
            else if (node.Kind == "call_expression" && Calls.CalleeName(node) == "catch" && Calls.Receiver(node) is not null
                && StringFlow.Arguments(node) is [var handler] && DoesNothing(handler))
            {
                yield return new TsRuleMatch(
                    node,
                    "This .catch handler drops the rejection without a word, so failures go unnoticed (CWE-390). Log or handle the error, or say in a comment why ignoring it is right.");
            }
        }
    }

    /// <summary><c>() =&gt; {}</c> and <c>function () {}</c>, without a comment.</summary>
    private static bool DoesNothing(TsNode handler)
    {
        handler = TsSyntaxTree.Unwrap(handler);
        return handler.Kind is "arrow_function" or "function_expression" or "function"
            && handler.Field("body") is { Kind: "statement_block" } body && !body.NamedChildren.Any();
    }
}
