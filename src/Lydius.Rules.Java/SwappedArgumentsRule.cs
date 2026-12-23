using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Calls of a method of the same file that pass two variables named like its parameters, but swapped.
/// </summary>
[LydiusRule(
    "java/swapped-arguments",
    FindingKind.Sast,
    "Arguments in another order than the parameters",
    Severity.Medium,
    "Calls of a method of the same file that pass two variables named like its parameters, but swapped.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2234",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class SwappedArgumentsRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Receiver(node) is not (null or { Kind: "this" }) || J.Methods(node.Tree, J.Name(node)) is not [{ } method] || J.Parameters(method) is not { Count: > 1 } parameters || J.Args(node).Count != parameters.Count)
        {
            return null;
        }

        var names = parameters.ConvertAll(J.ParameterName);
        var given = J.Args(node).Select(a => a.Kind == "identifier" ? a.Text : null).ToList();
        for (var i = 0; i < names.Count; i++)
        {
            if (given[i] is { } name && names.IndexOf(name) is >= 0 and var other && other != i && given[other] == names[i] && parameters[i].Field("type")?.Text == parameters[other].Field("type")?.Text)
            {
                return node.Parent?.Descendants("method_invocation").Count(c => J.Name(c) == J.Name(node)) > 1 ? null : At(node, $"The parameters are ({string.Join(", ", names)}): {name} and {names[i]} are swapped.");
            }
        }

        return null;
    }
}
