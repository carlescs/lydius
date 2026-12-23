using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Object literals and classes that declare the same name twice: the last one wins in silence.
/// </summary>
[LydiusRule(
    "typescript/duplicate-member",
    FindingKind.Sast,
    "Property or method declared twice",
    Severity.Medium,
    "Object literals and classes that declare the same name twice: the last one wins in silence.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1534",
    Group = "Reliability")]
public sealed class DuplicateMemberRule() : TypeScriptNodeRule("object", "class_body")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var member in node.NamedChildren)
        {
            var name = member.Kind switch
            {
                "pair" => member.Field("key"),
                "shorthand_property_identifier" => member,
                "method_definition" or "public_field_definition" or "field_definition" => member.Field("name") ?? member.Field("property"),
                _ => null,
            };
            if (name is null || name.Kind == "computed_property_name")
            {
                continue;
            }

            var accessor = member.Children.FirstOrDefault(c => c.Kind is "get" or "set")?.Kind;
            var isStatic = member.Children.Any(c => c.Kind == "static") ? "static " : string.Empty;
            if (!seen.Add($"{isStatic}{accessor} {(name.Kind == "private_property_identifier" ? "#" : string.Empty)}{Calls.Name(name) ?? name.Text}"))
            {
                return At(name, $"{name.Text} is declared twice, and only the last one counts. Rename or remove one.");
            }
        }

        return null;
    }
}
