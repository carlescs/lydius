using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@Transactional</c>, <c>@Async</c> or <c>@Cacheable</c> on private or final methods: Spring cannot step in.
/// </summary>
[LydiusRule(
    "java/proxied-method-not-public",
    FindingKind.Sast,
    "Private method with a proxied annotation",
    Severity.Medium,
    "@Transactional, @Async or @Cacheable on private or final methods: Spring cannot step in.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2230",
    Group = "Spring")]
public sealed class ProxiedMethodNotPublicRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        (J.Has(node, "private") || J.Has(node, "final") || J.Has(node, "static")) && J.Annotation(node, "Transactional", "Async", "Cacheable", "CachePut", "CacheEvict") is { } annotation ? At(annotation, "Spring cannot step in for this method, so the annotation does nothing. Make the method public.") : null;
}
