using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Getters that read, and setters that write, the property they define: they never end.
/// </summary>
[LydiusRule(
    "typescript/recursive-accessor",
    FindingKind.Sast,
    "Accessor that calls itself",
    Severity.High,
    "Getters that read, and setters that write, the property they define: they never end.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7725",
    Group = "Reliability")]
public sealed class RecursiveAccessorRule() : TypeScriptNodeRule("method_definition")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Children.FirstOrDefault(c => c.Kind is "get" or "set") is { } accessor && node.Field("name") is { Kind: "property_identifier" } name && node.Field("body") is { } body
            && Ts.Own(body).FirstOrDefault(m => m.Kind == "member_expression" && m.Field("object")?.Kind == "this" && m.Field("property")?.Text == name.Text && m.Field("property")?.Kind == "property_identifier"
                && (m.Parent is { Kind: "assignment_expression" } assignment && m.Equals(assignment.Field("left"))) == (accessor.Kind == "set")) is { } self && !node.Children.Any(c => c.Kind == "static")
            ? At(self, "This calls the accessor it is in, without end. Use the field behind it.")
            : null;
}
