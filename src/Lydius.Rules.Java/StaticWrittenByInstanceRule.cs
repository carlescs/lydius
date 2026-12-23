using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Methods and constructors that are not static but assign a static field of the class.
/// </summary>
[LydiusRule(
    "java/static-written-by-instance",
    FindingKind.Sast,
    "Static field changed by an object",
    Severity.Medium,
    "Methods and constructors that are not static but assign a static field of the class.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2696",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class StaticWrittenByInstanceRule() : JavaNodeRule("assignment_expression", "update_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if ((node.Kind == "assignment_expression" ? node.Field("left") : node.NamedChildren.FirstOrDefault()) is { Kind: "identifier" } name && J.VariableOf(name) is { IsField: true } field && J.Has(field.Declaration, "static") && J.Method(node) is { } method && !J.Has(method, "static") && !J.Has(method, "synchronized") && !J.HasTests(node.Tree) && !node.Ancestors().Any(a => a.Kind == "synchronized_statement") && !J.Annotations(method).Any(a => J.AnnotationName(a) != "Override"))
        {
            return At(node, $"All objects share {name.Text}, so they overwrite each other's value. Use a static method, or an AtomicInteger.");
        }

        return null;
    }
}
