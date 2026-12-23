using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@SpringBootApplication</c> or <c>@ComponentScan</c> in a class without a package: Spring reads every library.
/// </summary>
[LydiusRule(
    "java/default-package-scan",
    FindingKind.Sast,
    "Component scan from the default package",
    Severity.Medium,
    "@SpringBootApplication or @ComponentScan in a class without a package: Spring reads every library.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4602",
    Group = "Spring")]
public sealed class DefaultPackageScanRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Tree.Package.Length == 0 && node.Tree.TypeImports.Count > 0 && J.Annotation(node, "SpringBootApplication", "ComponentScan") is { } annotation && J.Element(annotation, "basePackages") is null && J.Element(annotation, "scanBasePackages") is null && J.Element(annotation, "value") is null ? At(annotation, "Spring searches all libraries. Put the class in a package.") : null;
}
