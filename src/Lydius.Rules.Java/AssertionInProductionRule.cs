using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// JUnit and AssertJ assertions in files with Spring or CDI components.
/// </summary>
[LydiusRule(
    "java/assertion-in-production",
    FindingKind.Sast,
    "Test assertion in production code",
    Severity.Medium,
    "JUnit and AssertJ assertions in files with Spring or CDI components.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5960",
    Group = "Tests")]
public sealed class AssertionInProductionRule() : JavaNodeRule("import_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Text is { } text && (text.Contains("org.junit.jupiter.api.Assertions", StringComparison.Ordinal) || text.Contains("org.junit.Assert", StringComparison.Ordinal) || text.Contains("org.assertj.core.api.Assertions", StringComparison.Ordinal) || text.Contains("junit.framework.Assert", StringComparison.Ordinal)) && node.Tree.Nodes("class_declaration").Any(c => J.Annotation(c, "Component", "Service", "Repository", "Controller", "RestController", "Configuration", "ApplicationScoped", "Singleton", "Entity") is not null) ? At(node, "The library is only there for tests, and the errors it throws are not exceptions. Use Objects.requireNonNull or an if.") : null;
}
