using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Private methods that use no member of the object.
/// </summary>
[LydiusRule(
    "java/could-be-static",
    FindingKind.Sast,
    "Private method that could be static",
    Severity.Low,
    "Private methods that use no member of the object.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2325",
    Group = "Performance",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class CouldBeStaticRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Has(node, "private") && !J.Has(node, "static") && node.Field("body") is { } body && J.Statements(body).Count > 0 && J.Owner(node) is { Kind: "class_declaration" } type && J.Superclass(type) is null && node.Parent!.Parent!.Parent?.Kind == "program" && J.Members(type).SelectMany(m => m.Kind == "field_declaration" ? m.Fields("declarator").Select(d => d.Field("name")!.Text) : m.Kind == "method_declaration" ? [m.Field("name")!.Text] : []).ToHashSet(StringComparer.Ordinal) is var members
            && !body.Descendants().Any(n => n.Kind is "this" or "super" || n.Kind == "identifier" && members.Contains(n.Text) || n.Kind == "method_invocation" && J.Receiver(n) is null) ? At(node.Field("name")!, "It uses nothing of the object. Make it static.") : null;
}
