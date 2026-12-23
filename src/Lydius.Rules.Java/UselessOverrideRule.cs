using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Methods whose body only passes the same arguments to <c>super</c>.
/// </summary>
[LydiusRule(
    "java/useless-override",
    FindingKind.Sast,
    "Override that only calls its parent",
    Severity.Low,
    "Methods whose body only passes the same arguments to super.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1185",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class UselessOverrideRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Field("name") is { } name && node.Field("body") is { } body && !J.HasComment(body) && J.Only(body) is { } only && (only.Kind == "return_statement" ? only.NamedChildren.FirstOrDefault() : J.Expression(only)) is { Kind: "method_invocation" } call && J.Receiver(call)?.Kind == "super" && J.Name(call) == name.Text && J.Args(call).Select(a => a.Text).SequenceEqual(J.Parameters(node).Select(J.ParameterName)) && J.Annotations(node).All(a => J.AnnotationName(a) == "Override") && !J.Has(node, "final") && !J.Has(node, "synchronized") && !J.Has(node, "public"))
        {
            return At(name, "This only calls the parent. Remove it.");
        }

        return null;
    }
}
