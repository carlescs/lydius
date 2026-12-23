using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Callers of an <c>@Async</c> method always get <c>null</c>, unless it returns <c>void</c> or a <c>Future</c>.
/// </summary>
[LydiusRule(
    "java/async-result",
    FindingKind.Sast,
    "@Async method that returns a plain value",
    Severity.Medium,
    "Callers of an @Async method always get null, unless it returns void or a Future.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6810",
    Group = "Spring")]
public sealed class AsyncResultRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, "Async") is not null && node.Field("type") is { Kind: not "void_type" } type && !J.Simple(type).EndsWith("Future", StringComparison.Ordinal) && J.Simple(type) is not ("CompletionStage" or "Uni" or "Mono" or "Flux") ? At(type, "Callers get null. Return void or CompletableFuture.") : null;
}
