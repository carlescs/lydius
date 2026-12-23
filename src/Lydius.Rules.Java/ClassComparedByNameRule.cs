using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>getClass().getName().equals("…")</c>: another class can have the name, and renaming breaks it.
/// </summary>
[LydiusRule(
    "java/class-compared-by-name",
    FindingKind.Sast,
    "Classes compared by name",
    Severity.Medium,
    "getClass().getName().equals(\"…\"): another class can have the name, and renaming breaks it.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1872",
    Group = "Reliability")]
public sealed class ClassComparedByNameRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "equals" && J.Args(node) is [{ } only] && (IsClassName(J.Receiver(node)) && (IsClassName(only) || only.Kind == "string_literal") || J.Receiver(node)?.Kind == "string_literal" && IsClassName(only)) ? At(node, "Another class can have this name. Use instanceof, or compare the classes.") : null;

    private static bool IsClassName(JavaNode? node) => node is not null && J.Name(node) is "getName" or "getSimpleName" && J.Receiver(node!) is { } type && (J.Name(type) == "getClass" || type.Kind == "class_literal");
}
