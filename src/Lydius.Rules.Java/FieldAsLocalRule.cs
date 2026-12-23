using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Private fields that one method uses, and always sets before it reads them.
/// </summary>
[LydiusRule(
    "java/field-as-local",
    FindingKind.Sast,
    "Private field used as a local variable",
    Severity.Low,
    "Private fields that one method uses, and always sets before it reads them.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1450",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class FieldAsLocalRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (!J.Has(node, "private") || J.Has(node, "final") || J.Has(node, "static") || J.Annotations(node).Any() || J.Owner(node) is not { } type || J.Annotations(type).Any() || node.Field("declarator") is not { } declarator || declarator.Field("value") is not null || node.NamedChildren.Count(c => c.Kind == "variable_declarator") > 1)
        {
            return null;
        }

        var name = declarator.Field("name")!.Text;
        var uses = node.Tree.Nodes("identifier").Where(i => i.Text == name && !i.Equals(declarator.Field("name"))).ToList();
        if (uses.Count < 2 || J.Method(uses[0]) is not { Kind: "method_declaration" } method || !uses.TrueForAll(u => J.Method(u)?.Equals(method) == true && !u.Ancestors().Any(a => a.Kind == "lambda_expression") && J.Owner(method)!.Equals(type)))
        {
            return null;
        }

        var target = uses[0].Parent is { Kind: "field_access" } own ? own : uses[0];
        return target.Parent is { Kind: "assignment_expression", Parent: { Kind: "expression_statement", Parent: { } body } } assignment && body.Equals(method.Field("body")) && J.Op(assignment) == "=" && assignment.Field("left")!.Equals(target) && !assignment.Field("right")!.Descendants("identifier").Any(i => i.Text == name)
            ? At(declarator, $"Only {method.Field("name")!.Text} uses {name}, and it sets it first. Make it a local variable.") : null;
    }
}
