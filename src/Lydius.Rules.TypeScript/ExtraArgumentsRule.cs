using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Calls of a function declared in the same file with more arguments than it takes: the rest are ignored.
/// </summary>
[LydiusRule(
    "typescript/extra-arguments",
    FindingKind.Sast,
    "More arguments than parameters",
    Severity.Medium,
    "Calls of a function declared in the same file with more arguments than it takes: the rest are ignored.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-930",
    Group = "Reliability")]
public sealed class ExtraArgumentsRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("function") is not { Kind: "identifier" } name || node.Field("arguments") is not { Kind: "arguments" })
        {
            return null;
        }

        if (Function(node.Tree, name.Text) is not { } function || !Calls.IsFunction(function) || Ts.Parameters(function) is not { } parameters || parameters.Exists(p => p.Kind == "rest_pattern" || p.Descendants("rest_pattern").Any())
            || node.Tree.Nodes("function_signature").Any(s => s.Field("name")?.Text == name.Text) || function.Descendants("identifier").Any(i => i.Text == "arguments"))
        {
            return null;
        }

        var args = Ts.Args(node);
        var count = parameters.Count(p => Ts.ParameterName(p) != "this" && p.Field("pattern")?.Text != "this");
        if (args.Count > count && !args.Exists(a => a.Kind == "spread_element") && !IsHidden(node, name.Text))
        {
            return At(args[count], $"{name.Text} takes {count} argument{(count == 1 ? string.Empty : "s")}, so this one is ignored. Remove it, or add the parameter.");
        }

        return null;
    }

    /// <summary>The only function of that name in the file.</summary>
    private static TsNode? Function(TsSyntaxTree tree, string name)
    {
        if (Ts.Declared(tree, name) is not [var only])
        {
            return null;
        }

        return only.Kind == "function_declaration" ? only : only.Field("value");
    }

    /// <summary>Whether a parameter of the same name hides the function, or the name gets another value.</summary>
    private static bool IsHidden(TsNode call, string name) =>
        call.Ancestors().Where(Calls.IsFunction).Any(f => Ts.Parameters(f).Exists(p => p.Text.Contains(name, StringComparison.Ordinal))) || call.Tree.Nodes("identifier").Any(i => i.Text == name && Ts.IsWritten(i));
}
