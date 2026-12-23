using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@Component("my-bean")</c>, <c>@Service("MyBean")</c> and <c>@Qualifier("my.bean")</c>.
/// </summary>
[LydiusRule(
    "java/bean-naming",
    FindingKind.Sast,
    "Bean name not in camelCase",
    Severity.Info,
    "@Component(\"my-bean\"), @Service(\"MyBean\") and @Qualifier(\"my.bean\").",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6830",
    Group = "Spring",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class BeanNamingRule() : JavaNodeRule("annotation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.AnnotationName(node) is "Component" or "Service" or "Repository" or "Controller" or "RestController" or "Configuration" or "Bean" or "Qualifier" && (J.Text(J.Element(node, "value")) ?? J.Text(J.Element(node, "name"))) is { Length: > 0 } name && (!char.IsLower(name[0]) || !name.All(char.IsLetterOrDigit)) && name[0] != '$' ? At(node, $"Bean names are in camelCase, like the ones Spring makes. Rename {name}.") : null;
}
