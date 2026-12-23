using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Fields of exception classes that are not <c>final</c>.
/// </summary>
[LydiusRule(
    "java/mutable-exception-field",
    FindingKind.Sast,
    "Exception with fields that change",
    Severity.Low,
    "Fields of exception classes that are not final.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1165",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class MutableExceptionFieldRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Owner(node) is { Kind: "class_declaration" } type && type.Field("name")!.Text.EndsWith("Exception", StringComparison.Ordinal) && !J.Has(node, "final") && !J.Has(node, "static") && !J.Has(node, "transient") ? At(node, "What went wrong does not change. Make the field final.") : null;
}
