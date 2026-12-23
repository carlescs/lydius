using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Inner classes that name no member of the class around them: each object keeps the outer one alive.
/// </summary>
[LydiusRule(
    "java/inner-class-could-be-static",
    FindingKind.Sast,
    "Inner class that could be static",
    Severity.Low,
    "Inner classes that name no member of the class around them: each object keeps the outer one alive.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2694",
    Group = "Performance",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class InnerClassCouldBeStaticRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent is { Kind: "class_body", Parent: { Kind: "class_declaration" } outer } && !J.Has(node, "static") && J.Annotation(node, "Nested") is null && J.Superclass(node) is null && outer.Parent?.Kind == "program" && J.Superclass(outer) is null && !node.Descendants().Any(n => n.Kind == "field_access" && n.Field("object")?.Text == outer.Field("name")!.Text || n.Kind == "this" && n.Parent?.Text == $"{outer.Field("name")!.Text}.this")
            && J.Members(outer).Where(m => !J.Has(m, "static")).SelectMany(m => m.Kind == "field_declaration" ? m.Fields("declarator").Select(d => d.Field("name")!.Text) : m.Kind == "method_declaration" ? [m.Field("name")!.Text] : []).ToHashSet(StringComparer.Ordinal) is var members && !node.Descendants("identifier").Any(i => members.Contains(i.Text)) && outer.Field("type_parameters") is null ? At(node.Field("name")!, "Each object keeps the outer one alive for nothing. Make it static.") : null;
}
