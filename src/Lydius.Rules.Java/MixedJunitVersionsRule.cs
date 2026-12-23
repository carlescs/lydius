using System.Text.RegularExpressions;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>org.junit.Assert</c>, <c>@Before</c> and <c>@After</c> of JUnit 4 in a file with <c>org.junit.jupiter</c>
/// tests.
/// </summary>
[LydiusRule(
    "java/mixed-junit-versions",
    FindingKind.Sast,
    "JUnit 4 in a JUnit 5 test",
    Severity.Low,
    "org.junit.Assert, @Before and @After of JUnit 4 in a file with org.junit.jupiter tests.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-8715",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class MixedJunitVersionsRule() : JavaNodeRule("import_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Text is { } text && Regex.IsMatch(text, @"org\.junit\.(?:Assert|Before|After|BeforeClass|AfterClass|Ignore|Rule)\b", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)) && node.Tree.TypeImports.GetValueOrDefault("Test") == "org.junit.jupiter.api.Test" ? At(node, "JUnit 5 ignores this, or reports it differently. Use org.junit.jupiter.api.") : null;
}
