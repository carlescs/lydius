using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>case</c> sections with statements that end without <c>break</c>, <c>return</c>, <c>throw</c> or
/// <c>continue</c>, and without a comment about it.
/// </summary>
[LydiusRule(
    "typescript/case-fallthrough",
    FindingKind.Sast,
    "case that runs into the next",
    Severity.Medium,
    "case sections with statements that end without break, return, throw or continue, and without a comment about it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-128",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class CaseFallthroughRule() : TypeScriptNodeRule("switch_case")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent?.NamedChildren.SkipWhile(c => !c.Equals(node)).Skip(1).FirstOrDefault(c => c.Kind is "switch_case" or "switch_default") is { } next && Ts.Statements(node) is [.., { } last] && !Leaves(last)
            && !node.Tree.Nodes("comment").Any(c => c.StartIndex > last.StartIndex && c.EndIndex <= next.StartIndex || c.StartLine == last.EndLine)
            ? At(last, "This goes on into the next case. Add a break, or a comment saying it is meant.")
            : null;

    private static bool Leaves(TsNode statement) => Ts.IsJump(statement) || statement.Kind switch
    {
        "statement_block" => Ts.Statements(statement) is [.., { } last] && Leaves(last),
        "if_statement" => statement.Field("consequence") is { } then && Leaves(then) && statement.Field("alternative")?.NamedChildren.FirstOrDefault() is { } other && Leaves(other),
        "switch_statement" => statement.Field("body")?.NamedChildren.Any(c => c.Kind == "switch_default") == true && statement.Descendants("return_statement").Any(),
        "try_statement" => TryLeaves(statement),
        "while_statement" or "for_statement" => statement.Descendants("return_statement").Any(),
        "expression_statement" => statement.NamedChildren.FirstOrDefault() is { Kind: "call_expression" } call && Ts.Callee(call) is "process.exit" or "assertNever" or "fail" or "Deno.exit",
        _ => false,
    };

    private static bool TryLeaves(TsNode statement) => statement.Field("finalizer")?.Field("body") is { } final && Leaves(final)
        || statement.Field("body") is { } body && Leaves(body) && (statement.Field("handler")?.Field("body") is not { } handler || Leaves(handler));
}
