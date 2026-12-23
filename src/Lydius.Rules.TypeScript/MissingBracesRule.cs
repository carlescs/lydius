using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>if</c>, <c>else</c> and loops whose body is a statement without braces.
/// </summary>
[LydiusRule(
    "typescript/missing-braces",
    FindingKind.Sast,
    "Branch or loop without braces",
    Severity.Low,
    "if, else and loops whose body is a statement without braces.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-121",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class MissingBracesRule() : TypeScriptNodeRule("if_statement", "for_statement", "for_in_statement", "while_statement", "do_statement", "else_clause")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Body(node) is { Kind: not "statement_block" } body && !(node.Kind == "else_clause" && body.Kind == "if_statement"))
        {
            return At(body, "Put this in braces, so a second statement added later belongs to it too.");
        }

        return null;
    }

    private static TsNode? Body(TsNode node) => node.Kind switch
    {
        "if_statement" => node.Field("consequence"),
        "else_clause" => node.NamedChildren.FirstOrDefault(c => c.Kind != "comment"),
        _ => node.Field("body"),
    };
}
