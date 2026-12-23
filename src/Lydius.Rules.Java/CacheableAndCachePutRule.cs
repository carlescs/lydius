using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// One skips the method, the other always runs it.
/// </summary>
[LydiusRule(
    "java/cacheable-and-cache-put",
    FindingKind.Sast,
    "@Cacheable together with @CachePut",
    Severity.Medium,
    "One skips the method, the other always runs it.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-7179",
    Group = "Spring",
    IsCodeSmell = true)]
public sealed class CacheableAndCachePutRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, "Cacheable") is not null && J.Annotation(node, "CachePut") is { } put ? At(put, "One skips the method, the other always runs it. Keep one.") : null;
}
