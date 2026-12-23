using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>toString()</c>, <c>equals(Object)</c>, <c>hashCode()</c> and methods of a parent in the same file without
/// <c>@Override</c>.
/// </summary>
[LydiusRule(
    "java/missing-override",
    FindingKind.Sast,
    "Override without @Override",
    Severity.Info,
    "toString(), equals(Object), hashCode() and methods of a parent in the same file without @Override.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1161",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class MissingOverrideRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        !J.Has(node, "static") && !J.Has(node, "private") && J.Annotation(node, "Override") is null && node.Field("name") is { } name && J.Owner(node) is { Kind: "class_declaration" or "enum_declaration" or "record_declaration" or "object_creation_expression" } type && ((name.Text is "toString" or "hashCode" && J.Parameters(node).Count == 0 || name.Text == "equals" && J.Parameters(node) is [{ } only] && J.Simple(only.Field("type")) == "Object") && J.Has(node, "public") || Overrides(node, type, name.Text)) ? At(name, "Without @Override nobody notices when the parent changes.") : null;

    private static bool Overrides(JavaNode node, JavaNode type, string name)
    {
        var parents = J.Interfaces(type).Append(J.Superclass(type)).Select(J.Simple).Where(p => p.Length > 0).ToHashSet(StringComparer.Ordinal);
        return parents.Count > 0 && node.Tree.Nodes("class_declaration", "interface_declaration").Any(c => parents.Contains(c.Field("name")!.Text) && !c.Equals(type) && !c.Ancestors().Contains(type) && J.Members(c).Any(m => m.Kind == "method_declaration" && m.Field("name")?.Text == name && !J.Has(m, "private") && !J.Has(m, "static")
            && J.Parameters(m).Select(p => p.Field("type")?.Text).SequenceEqual(J.Parameters(node).Select(p => p.Field("type")?.Text))));
    }
}
