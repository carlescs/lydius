using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>get name()</c> that returns another field although <c>_name</c> exists: usually a copy that was not changed.
/// </summary>
[LydiusRule(
    "typescript/accessor-of-another-field",
    FindingKind.Sast,
    "Accessor for another field",
    Severity.Medium,
    "get name() that returns another field although _name exists: usually a copy that was not changed.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4275",
    Group = "Reliability")]
public sealed class AccessorOfAnotherFieldRule() : TypeScriptNodeRule("method_definition")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Children.FirstOrDefault(c => c.Kind is "get" or "set") is not { } accessor || node.Field("name")?.Text is not { } name || node.Parent is not { Kind: "class_body" } body || Ts.Only(node.Field("body")) is not { } statement)
        {
            return null;
        }

        var target = accessor.Kind == "get" ? Returned(statement) : Assigned(statement);
        if (target is not { Kind: "member_expression" } || target.Field("object")?.Kind != "this" || target.Field("property")?.Text is not { } field || field.Trim('_', '#') == name)
        {
            return null;
        }

        var fields = body.NamedChildren.Where(m => m.Kind is "public_field_definition" or "field_definition").Select(m => (m.Field("name") ?? m.Field("property"))?.Text).ToList();
        return fields.Contains("_" + name) || fields.Contains("#" + name) ? At(target, $"{name} has a field of its own, but this uses {field}. Use the field of the same name.") : null;
    }

    private static TsNode? Returned(TsNode statement) => statement.Kind == "return_statement" ? statement.NamedChildren.FirstOrDefault() : null;

    private static TsNode? Assigned(TsNode statement) => statement.NamedChildren.FirstOrDefault() is { Kind: "assignment_expression" } assignment ? assignment.Field("left") : null;
}
