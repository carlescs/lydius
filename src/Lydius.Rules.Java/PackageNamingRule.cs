using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Packages with capital letters.
/// </summary>
[LydiusRule(
    "java/package-naming",
    FindingKind.Sast,
    "Package name in another style",
    Severity.Low,
    "Packages with capital letters.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-120",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class PackageNamingRule() : JavaNodeRule("package_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Tree.Package.Any(char.IsAsciiLetterUpper) ? At(node, "Java writes package names in lower case.") : null;
}
