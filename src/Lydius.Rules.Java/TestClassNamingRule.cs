using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Classes with tests whose name does not start or end with <c>Test</c>, <c>Tests</c>, <c>TestCase</c> or <c>IT</c>:
/// Maven does not run them.
/// </summary>
[LydiusRule(
    "java/test-class-naming",
    FindingKind.Sast,
    "Test class not named like one",
    Severity.Info,
    "Classes with tests whose name does not start or end with Test, Tests, TestCase or IT: Maven does not run them.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3577",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class TestClassNamingRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent?.Kind == "program" && J.Members(node).Any(J.IsTest) && node.Field("name") is { } name && !(name.Text.StartsWith("Test", StringComparison.Ordinal) || name.Text.EndsWith("Test", StringComparison.Ordinal) || name.Text.EndsWith("Tests", StringComparison.Ordinal) || name.Text.EndsWith("TestCase", StringComparison.Ordinal) || name.Text.EndsWith("IT", StringComparison.Ordinal)) ? At(name, "Maven only runs classes named …Test, …Tests, …TestCase or Test….") : null;
}
