using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Private fields set only where they are declared or in the constructor, without <c>final</c>.
/// </summary>
[LydiusRule(
    "java/field-could-be-final",
    FindingKind.Sast,
    "Private field that never changes",
    Severity.Info,
    "Private fields set only where they are declared or in the constructor, without final.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9438",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class FieldCouldBeFinalRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Has(node, "private") && !J.Has(node, "final") && !J.Has(node, "volatile") && !J.Has(node, "transient") && !J.Annotations(node).Any() && node.Fields("declarator").ToList() is [{ } only] && only.Field("name") is { } name && J.Owner(node) is { Kind: "class_declaration" } type && !J.Annotations(type).Any()
            && node.Tree.Nodes("identifier").Where(i => i.Text == name.Text && !i.Equals(name)).ToList() is var uses && (only.Field("value") is not null ? !uses.Exists(IsChanged) : J.Members(type).Where(m => m.Kind == "constructor_declaration").ToList() is { Count: 1 } constructors && uses.Where(IsChanged).ToList() is [{ } single] && single.Parent?.Kind is "assignment_expression" or "field_access" && single.Ancestors().FirstOrDefault(a => a.Kind == "expression_statement")?.Parent?.Parent?.Equals(constructors[0]) == true))
        {
            return At(name, "Make it final, so readers know it never changes.");
        }

        return null;
    }

    private static bool IsChanged(JavaNode name) => J.IsWritten(name) || name.Parent is { Kind: "field_access" } access && access.Parent is { Kind: "assignment_expression" or "update_expression" } change && (change.Kind == "update_expression" || access.Equals(change.Field("left")));
}
