using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@Cacheable</c> on interface methods only works with some proxies.
/// </summary>
[LydiusRule(
    "java/cache-on-interface",
    FindingKind.Sast,
    "Cache annotation on an interface",
    Severity.Medium,
    "@Cacheable on interface methods only works with some proxies.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-7180",
    Group = "Spring",
    IsCodeSmell = true)]
public sealed class CacheOnInterfaceRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent?.Kind == "interface_body" && J.Annotation(node, "Cacheable", "CachePut", "CacheEvict") is { } annotation && !J.Interfaces(J.Owner(node)).Any() && J.Annotation(J.Owner(node), "FeignClient", "HttpExchange") is null ? At(annotation, "It only works with some proxies. Put it on the class.") : null;
}
