using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>verify(a).b(any(), 1)</c>: Mockito wants matchers for all arguments, and throws.
/// </summary>
[LydiusRule(
    "java/mixed-argument-matchers",
    FindingKind.Sast,
    "Mockito matcher next to a plain value",
    Severity.High,
    "verify(a).b(any(), 1): Mockito wants matchers for all arguments, and throws.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6073",
    Group = "Tests")]
public sealed class MixedArgumentMatchersRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Receiver(node) is { } receiver && (J.Name(receiver) is "verify" or "given" || node.Parent?.Parent is { } outer && J.Name(outer) is "when" && J.Receiver(outer) is null or { Text: "Mockito" }) && J.Args(node) is { Count: > 1 } args && args.Any(IsMatcher) && args.FirstOrDefault(a => J.IsLiteral(a)) is { } plain ? At(plain, "With one matcher, all arguments need one, or Mockito throws. Write eq(…).") : null;

    private static bool IsMatcher(JavaNode node) => J.Name(node) is "any" or "anyInt" or "anyString" or "anyLong" or "anyBoolean" or "eq" or "anyList" or "anyMap" or "argThat" or "isNull" or "notNull" && J.Receiver(node) is null or { Text: "ArgumentMatchers" or "Mockito" or "Matchers" };
}
