using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>class Address { String address; }</c>: which of the two does the code mean?
/// </summary>
[LydiusRule(
    "java/field-named-like-class",
    FindingKind.Sast,
    "Field named like its class",
    Severity.Info,
    "class Address { String address; }: which of the two does the code mean?",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1700",
    Group = "Naming",
    IsCodeSmell = true)]
public sealed class FieldNamedLikeClassRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        !J.Has(node, "static") && node.Field("declarator")?.Field("name") is { } name && J.Owner(node)?.Field("name")?.Text is { } type && string.Equals(name.Text, type, StringComparison.OrdinalIgnoreCase) && node.Field("type")?.Text != type ? At(name, "Say what is in the field, such as its text or its number.") : null;
}
