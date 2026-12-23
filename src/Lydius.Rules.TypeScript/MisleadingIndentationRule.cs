using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// A statement indented like the body of the <c>if</c> or loop without braces before it, but that always runs.
/// </summary>
[LydiusRule(
    "typescript/misleading-indentation",
    FindingKind.Sast,
    "Indented statement that belongs to nothing",
    Severity.Medium,
    "A statement indented like the body of the if or loop without braces before it, but that always runs.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2681",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class MisleadingIndentationRule() : TypeScriptNodeRule("if_statement", "for_statement", "for_in_statement", "while_statement")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Body(node) is { Kind: not ("statement_block" or "empty_statement") } body && body.StartLine > node.StartLine && Ts.Sibling(node, 1) is { } next && next.StartLine > body.EndLine
            && Column(next) == Column(body) && Column(body) > Column(node))
        {
            return At(next, "This looks like part of the statement above, but always runs. Add braces, or fix the indentation.");
        }

        return null;
    }

    private static int Column(TsNode node) => node.StartIndex - (node.Tree.Text.LastIndexOf('\n', Math.Max(0, node.StartIndex - 1)) + 1);

    /// <summary>The body of the statement; none for an if with an else.</summary>
    private static TsNode? Body(TsNode node)
    {
        if (node.Kind != "if_statement")
        {
            return node.Field("body");
        }

        return node.Field("alternative") is null ? node.Field("consequence") : null;
    }
}
