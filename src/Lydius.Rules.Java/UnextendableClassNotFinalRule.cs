using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Nobody outside can derive from it: <c>final</c> says so.
/// </summary>
[LydiusRule(
    "java/unextendable-class-not-final",
    FindingKind.Sast,
    "Class with only private constructors that is not final",
    Severity.Info,
    "Nobody outside can derive from it: final says so.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2974",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class UnextendableClassNotFinalRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        !J.Has(node, "final") && !J.Has(node, "abstract") && !J.Has(node, "sealed") && J.Members(node).Where(m => m.Kind == "constructor_declaration").ToList() is { Count: > 0 } constructors && constructors.TrueForAll(c => J.Has(c, "private")) && !J.Annotations(node).Any() && !node.Tree.Nodes("superclass").Any(s => J.Simple(s.NamedChildren.FirstOrDefault()) == node.Field("name")!.Text) && !node.Tree.Nodes("object_creation_expression").Any(n => n.NamedChildren.Any(c => c.Kind == "class_body") && J.Simple(n.Field("type")) == node.Field("name")!.Text) ? At(node.Field("name")!, "Nobody outside can derive from it. Say final.") : null;
}
