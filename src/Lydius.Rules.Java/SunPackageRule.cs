using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Imports of <c>sun.*</c> and <c>com.sun.*</c> classes that are no API.
/// </summary>
[LydiusRule(
    "java/sun-package",
    FindingKind.Sast,
    "Class of the JDK's own packages",
    Severity.Medium,
    "Imports of sun.* and com.sun.* classes that are no API.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1191",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class SunPackageRule() : JavaNodeRule("import_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.FirstOrDefault()?.Text is { } name && (name.StartsWith("sun.", StringComparison.Ordinal) || name.StartsWith("com.sun.org.", StringComparison.Ordinal) || name.StartsWith("jdk.internal.", StringComparison.Ordinal)) ? At(node, "Another Java version may not have it. Use a public API.") : null;
}
