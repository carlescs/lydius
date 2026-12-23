using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Private fields that only their declaration or the constructor sets.
/// </summary>
[LydiusRule(
    "typescript/field-could-be-readonly",
    FindingKind.Sast,
    "Private field that could be readonly",
    Severity.Low,
    "Private fields that only their declaration or the constructor sets.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2933",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class FieldCouldBeReadonlyRule() : TypeScriptNodeRule("public_field_definition")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("name") is not { } name || node.Children.Any(c => c.Kind is "readonly" or "static" or "accessor" or "declare") || node.Parent is not { Kind: "class_body" } body || node.NamedChildren.Any(c => c.Kind == "decorator") || Ts.IsDecorated(node)
            || name.Kind != "private_property_identifier" && !node.NamedChildren.Any(c => c.Kind == "accessibility_modifier" && c.Text == "private"))
        {
            return null;
        }

        var writes = body.Descendants("member_expression").Where(m => m.Field("property")?.Text == name.Text && IsChanged(m)).ToList();
        return (node.Field("value") is not null || writes.Count > 0) && writes.TrueForAll(w => Calls.EnclosingFunction(w) is { Kind: "method_definition" } method && method.Field("name")?.Text == "constructor") && !node.Tree.Nodes("object_pattern", "array_pattern").Any(p => p.Text.Contains("this." + name.Text, StringComparison.Ordinal))
            ? At(name, $"Only the constructor sets {name.Text}. Make it readonly.")
            : null;
    }

    private static bool IsChanged(TsNode member)
    {
        var node = member;
        while (node.Parent is { Kind: "non_null_expression" or "parenthesized_expression" or "as_expression" } parent)
        {
            node = parent;
        }

        return node.Parent is { Kind: "assignment_expression" or "augmented_assignment_expression" } assignment && node.Equals(assignment.Field("left")) || node.Parent?.Kind is "update_expression" or "array_pattern" or "pair_pattern" || node.Parent is { Kind: "unary_expression" } unary && Ts.Op(unary) == "delete"
            || node.Parent is { Kind: "for_in_statement" } loop && node.Equals(loop.Field("left"));
    }
}
