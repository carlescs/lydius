using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Calls of a function of the same file whose arguments carry the names of its parameters, but in another order.
/// </summary>
[LydiusRule(
    "typescript/swapped-arguments",
    FindingKind.Sast,
    "Arguments in the wrong order",
    Severity.Medium,
    "Calls of a function of the same file whose arguments carry the names of its parameters, but in another order.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2234",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class SwappedArgumentsRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("function") is not { Kind: "identifier" } name || Ts.Args(node) is not { Count: > 1 } args || !args.TrueForAll(a => a.Kind == "identifier") || node.Tree.Nodes("function_declaration").Where(f => f.Field("name")?.Text == name.Text).ToList() is not [var function])
        {
            return null;
        }

        var parameters = Ts.Parameters(function).Select(Ts.ParameterName).ToList();
        for (var i = 0; i < args.Count && i < parameters.Count; i++)
        {
            var other = parameters.IndexOf(args[i].Text);
            if (other >= 0 && other != i && other < args.Count && args[other].Text == parameters[i])
            {
                return At(node, $"{args[i].Text} and {args[other].Text} are the other way round in {name.Text}. Swap them.");
            }
        }

        return null;
    }
}
