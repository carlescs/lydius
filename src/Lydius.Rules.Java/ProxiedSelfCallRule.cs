using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Calls of an <c>@Transactional</c>, <c>@Async</c> or <c>@Cacheable</c> method of the same class: the annotation
/// does nothing.
/// </summary>
[LydiusRule(
    "java/proxied-self-call",
    FindingKind.Sast,
    "Proxied method called from its own class",
    Severity.Medium,
    "Calls of an @Transactional, @Async or @Cacheable method of the same class: the annotation does nothing.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6809",
    Group = "Spring",
    IsCodeSmell = true)]
public sealed class ProxiedSelfCallRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Receiver(node) is null or { Kind: "this" } && J.Method(node) is { } caller && J.MethodNamed(J.Owner(caller), J.Name(node), J.Args(node).Count) is { } method && J.Annotation(method, "Transactional", "Async", "Cacheable", "CacheEvict") is { } annotation && !method.Equals(caller) && J.Annotation(caller, J.AnnotationName(annotation)) is null && !(J.AnnotationName(annotation) == "Transactional" && J.Annotation(J.Owner(caller), "Transactional") is not null) && node.Tree.Text.Contains("org.springframework", StringComparison.Ordinal) ? At(node, $"Spring does not see this call, so @{J.AnnotationName(annotation)} does nothing. Move the method to another class.") : null;
}
