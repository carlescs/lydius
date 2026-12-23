using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Files that import <c>org.junit.Test</c>: JUnit 5 has parameters, nested classes and its own assertions.
/// </summary>
[LydiusRule(
    "java/junit4-test",
    FindingKind.Sast,
    "JUnit 4 test",
    Severity.Info,
    "Files that import org.junit.Test: JUnit 5 has parameters, nested classes and its own assertions.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5793",
    Group = "Modernization",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class Junit4TestRule() : JavaNodeRule("import_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Text is "import org.junit.Test;" or "import org.junit.*;" ? At(node, "Move to JUnit 5: org.junit.jupiter.api.Test.") : null;
}
