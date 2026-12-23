using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Local arrays, maps and sets that are read but that nothing ever fills.
/// </summary>
[LydiusRule(
    "typescript/empty-collection-read",
    FindingKind.Sast,
    "Collection that is always empty",
    Severity.Medium,
    "Local arrays, maps and sets that are read but that nothing ever fills.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4158",
    Group = "Reliability")]
public sealed class EmptyCollectionReadRule() : TypeScriptNodeRule("variable_declarator")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("name") is not { Kind: "identifier" } name || node.Parent?.Children.FirstOrDefault()?.Kind != "const" || Calls.EnclosingFunction(node) is not { } function
            || node.Field("value") is not { } value || !(value.Kind == "array" && !value.NamedChildren.Any() || value.Kind == "new_expression" && value.Field("constructor")?.Text is "Map" or "Set" && Ts.Args(value).Count == 0))
        {
            return null;
        }

        var uses = function.Descendants().Where(n => n.Kind is "identifier" or "shorthand_property_identifier" && n.Text == name.Text && !n.Equals(name)).ToList();
        return uses.Count > 0 && uses.TrueForAll(OnlyReads) ? At(name, $"Nothing ever fills {name.Text}, so this is always empty. Fill it, or remove it.") : null;
    }

    private static bool OnlyReads(TsNode use) => use.Parent switch
    {
        { Kind: "for_in_statement" } loop => use.Equals(loop.Field("right")),
        { Kind: "subscript_expression" } element => element.Parent?.Kind is "variable_declarator" or "binary_expression" or "arguments" or "return_statement",
        { Kind: "member_expression" } member => member.Field("property")?.Text is "forEach" or "map" or "filter" or "join" or "get" or "has" or "includes" or "indexOf" or "find" or "some" or "every" or "reduce" or "keys" or "values" or "entries"
            && member.Parent?.Kind == "call_expression",
        _ => false,
    };
}
