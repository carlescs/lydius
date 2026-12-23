using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// The name of the bean comes from <c>@Bean</c>; the qualifier only adds another.
/// </summary>
[LydiusRule(
    "java/qualifier-on-bean",
    FindingKind.Sast,
    "@Qualifier on a @Bean method",
    Severity.Low,
    "The name of the bean comes from @Bean; the qualifier only adds another.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6831",
    Group = "Spring")]
public sealed class QualifierOnBeanRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, "Bean") is not null && J.Annotation(node, "Qualifier") is { } qualifier ? At(qualifier, "Name the bean in @Bean(\"…\") instead.") : null;
}
