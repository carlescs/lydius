using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>public</c> on JUnit 5 test classes and methods, which they do not need.
/// </summary>
[LydiusRule(
    "java/public-junit5-test",
    FindingKind.Sast,
    "public JUnit 5 test",
    Severity.Info,
    "public on JUnit 5 test classes and methods, which they do not need.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5786",
    Group = "Tests",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class PublicJunit5TestRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsTest(node) && J.Has(node, "public") && node.Tree.Text.Contains("org.junit.jupiter", StringComparison.Ordinal) ? At(node.Field("name")!, "JUnit 5 does not need public.") : null;
}
