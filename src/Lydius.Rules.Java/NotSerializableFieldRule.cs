using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Fields of <c>Serializable</c> classes with a type of the same file that is not, and that are not <c>transient</c>.
/// </summary>
[LydiusRule(
    "java/not-serializable-field",
    FindingKind.Sast,
    "Field that cannot be saved",
    Severity.Low,
    "Fields of Serializable classes with a type of the same file that is not, and that are not transient.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1948",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class NotSerializableFieldRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        !J.Has(node, "static") && !J.Has(node, "transient") && J.Implements(J.Owner(node), "java.io.Serializable") && J.Simple(node.Field("type")) is { Length: > 0 } name && node.Tree.Nodes("class_declaration").FirstOrDefault(c => c.Field("name")?.Text == name) is { } type && J.Superclass(type) is null && !J.Interfaces(type).Any() ? At(node, $"Saving this throws, as {name} is not Serializable. Make it so, or the field transient.") : null;
}
