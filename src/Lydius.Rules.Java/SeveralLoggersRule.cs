using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Classes with more than one logger field of the same type.
/// </summary>
[LydiusRule(
    "java/several-loggers",
    FindingKind.Sast,
    "Class with two loggers",
    Severity.Low,
    "Classes with more than one logger field of the same type.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9436",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class SeveralLoggersRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        IsLogger(node) && J.Members(J.Owner(node)).TakeWhile(m => !m.Equals(node)).Any(m => m.Kind == "field_declaration" && IsLogger(m)) && node.Field("declarator")?.Field("value") is { } value && J.Arg(value, 0) is { Kind: "class_literal" } ? At(node, "One logger per class is enough. Remove this one.") : null;

    private static bool IsLogger(JavaNode node) => node.Tree.IsAnyType(node.Field("type"), "org.slf4j.Logger", "java.util.logging.Logger", "org.apache.logging.log4j.Logger", "org.apache.commons.logging.Log", "org.apache.log4j.Logger");
}
