using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>List a</c> and <c>new ArrayList()</c> for the collections of <c>java.util</c>.
/// </summary>
[LydiusRule(
    "java/raw-type",
    FindingKind.Sast,
    "Collection without an element type",
    Severity.Low,
    "List a and new ArrayList() for the collections of java.util.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3740",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RawTypeRule() : JavaNodeRule("local_variable_declaration", "field_declaration", "formal_parameter")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("type") is { Kind: "type_identifier" } type && node.Tree.IsAnyType(type, "java.util.List", "java.util.Map", "java.util.Set", "java.util.Collection", "java.util.ArrayList", "java.util.HashMap", "java.util.HashSet", "java.util.Iterator") && !(node.Kind == "formal_parameter" && J.Annotation(node.Parent!.Parent!, "Override") is not null) ? At(type, "The compiler cannot check what goes in. Write the element type.") : null;
}
