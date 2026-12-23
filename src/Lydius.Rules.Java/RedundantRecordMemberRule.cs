using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Accessors that only return the component, and canonical constructors that only assign.
/// </summary>
[LydiusRule(
    "java/redundant-record-member",
    FindingKind.Sast,
    "Record member that Java writes itself",
    Severity.Info,
    "Accessors that only return the component, and canonical constructors that only assign.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6207",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantRecordMemberRule() : JavaNodeRule("method_declaration", "compact_constructor_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Parent?.Parent is { Kind: "record_declaration" } record && node.Field("body") is { } body && (node.Kind == "compact_constructor_declaration" ? !body.NamedChildren.Any() && !J.Annotations(node).Any() : J.Parameters(node).Count == 0 && J.Annotations(node).All(a => J.AnnotationName(a) == "Override") && J.Only(body) is { Kind: "return_statement" } only && only.NamedChildren.FirstOrDefault()?.Text is { } text && (text == node.Field("name")!.Text || text == $"this.{node.Field("name")!.Text}") && J.Parameters(record).Exists(p => J.ParameterName(p) == node.Field("name")!.Text)))
        {
            return At(node.Field("name") ?? node, "Records have this already. Remove it.");
        }

        return null;
    }
}
