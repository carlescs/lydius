using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Last parameters of functions that are not exported, passed around or part of a class, which the body never reads
/// (names that start with <c>_</c> are left out).
/// </summary>
[LydiusRule(
    "typescript/unused-parameter",
    FindingKind.Sast,
    "Parameter never used",
    Severity.Low,
    "Last parameters of functions that are not exported, passed around or part of a class, which the body never reads (names that start with _ are left out).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1172",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class UnusedParameterRule() : TypeScriptNodeRule("function_declaration")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Parent?.Kind == "export_statement" || Ts.Parameters(node) is not [.., { } last] || Ts.ParameterName(last) is not { } name || name[0] == '_' || node.Field("body") is not { } body || Ts.Statements(body).Count == 0 || node.Field("name")?.Text is not { } function)
        {
            return null;
        }

        var isPassedAround = node.Tree.Nodes("identifier", "shorthand_property_identifier").Any(i => i.Text == function && !(i.Parent is { Kind: "call_expression" } call && i.Equals(call.Field("function"))) && !i.Equals(node.Field("name")));
        return !isPassedAround && !body.Descendants().Any(d => d.Kind is "identifier" or "shorthand_property_identifier" && (d.Text == name || d.Text == "arguments")) ? At(last, $"The function never reads {name}. Remove it.") : null;
    }
}
