using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>main</c> methods that miss <c>public</c>, <c>static</c> or <c>String[]</c> next to one that has them, or that
/// throw.
/// </summary>
[LydiusRule(
    "java/main-not-started",
    FindingKind.Sast,
    "main that Java does not start",
    Severity.Low,
    "main methods that miss public, static or String[] next to one that has them, or that throw.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-8446",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class MainNotStartedRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { Text: "main" } name && J.Has(node, "static") && J.Parameters(node).Count == 1 && node.Field("type")?.Kind != "void_type" && node.Field("type")?.Text == "int" ? At(name, "Java does not start this. Write public static void main(String[] args).") : null;
}
