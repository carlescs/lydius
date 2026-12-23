using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Serializable</c> classes without the field: any change makes saved objects unreadable.
/// </summary>
[LydiusRule(
    "java/missing-serial-version",
    FindingKind.Sast,
    "Serializable class without serialVersionUID",
    Severity.Low,
    "Serializable classes without the field: any change makes saved objects unreadable.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2057",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class MissingSerialVersionRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Implements(node, "java.io.Serializable") && !J.Has(node, "abstract") && !J.Members(node).Any(m => m.Kind == "field_declaration" && m.Field("declarator")?.Field("name")?.Text == "serialVersionUID") ? At(node.Field("name")!, "Any change makes saved objects unreadable. Add a serialVersionUID.") : null;
}
