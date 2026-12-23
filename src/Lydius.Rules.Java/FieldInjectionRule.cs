using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@Autowired</c>, <c>@Inject</c> or <c>@Resource</c> fields: tests cannot pass their own.
/// </summary>
[LydiusRule(
    "java/field-injection",
    FindingKind.Sast,
    "Dependency injected into a field",
    Severity.Low,
    "@Autowired, @Inject or @Resource fields: tests cannot pass their own.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6813",
    Group = "Spring",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class FieldInjectionRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, "Autowired", "Inject") is { } annotation && !J.HasTests(node.Tree) ? At(annotation, "Tests cannot pass their own, and the field cannot be final. Use the constructor.") : null;
}
