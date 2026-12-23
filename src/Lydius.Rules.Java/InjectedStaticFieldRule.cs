using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@Autowired</c>, <c>@Value</c> and <c>@Inject</c> on <c>static</c> fields: Spring leaves them <c>null</c>.
/// </summary>
[LydiusRule(
    "java/injected-static-field",
    FindingKind.Sast,
    "Injection into a static field",
    Severity.High,
    "@Autowired, @Value and @Inject on static fields: Spring leaves them null.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-7178",
    Group = "Spring",
    IsCodeSmell = true)]
public sealed class InjectedStaticFieldRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Has(node, "static") && J.Annotation(node, "Autowired", "Value", "Inject", "Resource") is { } annotation ? At(annotation, "Spring leaves static fields null. Remove static, or use a setter.") : null;
}
