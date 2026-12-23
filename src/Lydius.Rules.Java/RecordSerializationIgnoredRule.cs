using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>writeObject</c>, <c>readObject</c>, <c>serialPersistentFields</c> and a <c>serialVersionUID</c> of 0 in
/// records.
/// </summary>
[LydiusRule(
    "java/record-serialization-ignored",
    FindingKind.Sast,
    "Serialization member that records ignore",
    Severity.Low,
    "writeObject, readObject, serialPersistentFields and a serialVersionUID of 0 in records.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6209",
    Group = "Reliability")]
public sealed class RecordSerializationIgnoredRule() : JavaNodeRule("record_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Members(node).FirstOrDefault(m => m.Kind == "method_declaration" && m.Field("name")?.Text is "writeObject" or "readObject" or "readObjectNoData" or "writeExternal" or "readExternal" || m.Kind == "field_declaration" && m.Field("declarator") is { } field && (field.Field("name")?.Text == "serialPersistentFields" || field.Field("name")?.Text == "serialVersionUID" && J.Integer(field.Field("value")) == 0)) is { } ignored ? At(ignored, "Java ignores this in records. Remove it.") : null;
}
