using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Private fields, methods, constructors aside, and classes that nothing in the file names (those with annotations
/// are left out).
/// </summary>
[LydiusRule(
    "java/unused-private-member",
    FindingKind.Sast,
    "Unused private member",
    Severity.Low,
    "Private fields, methods, constructors aside, and classes that nothing in the file names (those with annotations are left out).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1068",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class UnusedPrivateMemberRule() : JavaNodeRule("field_declaration", "method_declaration", "class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (!J.Has(node, "private") || J.Annotations(node).Any(a => J.AnnotationName(a) is not ("SuppressWarnings" or "Deprecated" or "Nullable" or "NonNull")) || J.Owner(node) is { } type && J.Annotations(type).Any(a => J.AnnotationName(a) is "Data" or "Getter" or "Value" or "Setter" or "Builder" or "ToString" or "AllArgsConstructor" or "RequiredArgsConstructor" or "ConfigurationProperties"))
        {
            return null;
        }

        var name = node.Kind == "field_declaration" ? node.Field("declarator")?.Field("name") : node.Field("name");
        if (name is null || name.Text is "serialVersionUID" or "serialPersistentFields" or "writeObject" or "readObject" or "readResolve" or "writeReplace" or "readObjectNoData" || node.Tree.Text.Contains(" native ", StringComparison.Ordinal))
        {
            return null;
        }

        var uses = J.Count(node.Tree, name.Text);
        var own = node.Kind == "method_declaration" ? J.Methods(node.Tree, name.Text).Count + node.Descendants("method_invocation").Count(c => J.Name(c) == name.Text && J.Methods(node.Tree, name.Text).Count == 1)
            : node.Kind == "class_declaration" ? 1 + node.Descendants().Count(i => i.Kind is "identifier" or "type_identifier" && i.Text == name.Text) - 1 : 1;
        return uses <= own && !node.Tree.Text.Contains($"\"{name.Text}\"", StringComparison.Ordinal) ? At(name, $"Nothing uses {name.Text}. Remove it.") : null;
    }
}
