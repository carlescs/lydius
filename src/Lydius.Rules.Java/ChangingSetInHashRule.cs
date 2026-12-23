using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>HashSet</c> or <c>HashMap</c> keys of a class of the same file that has <c>equals</c> but no <c>hashCode</c>.
/// </summary>
[LydiusRule(
    "java/changing-set-in-hash",
    FindingKind.Sast,
    "Class without hashCode in a hash set or map",
    Severity.Medium,
    "HashSet or HashMap keys of a class of the same file that has equals but no hashCode.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2141",
    Group = "Reliability")]
public sealed class ChangingSetInHashRule() : JavaNodeRule("object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.IsNew(node, "java.util.HashSet", "java.util.HashMap") && (node.Field("type") is { Kind: "generic_type" } type && type.NamedChildren.Last().NamedChildren.Any() ? type : node.Parent?.Parent?.Field("type")) is { Kind: "generic_type" } typed && J.Simple(typed.NamedChildren.Last().NamedChildren.FirstOrDefault()) is { Length: > 0 } name && node.Tree.Nodes("class_declaration").FirstOrDefault(c => c.Field("name")?.Text == name) is { } declared && J.MethodNamed(declared, "equals", 1) is not null && J.MethodNamed(declared, "hashCode", 0) is null && J.Superclass(declared) is null)
        {
            return At(node, $"Equal {name} objects are not found, as {name} has no hashCode.");
        }

        return null;
    }
}
