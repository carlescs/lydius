using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>verify(a).b(eq(1), eq(2))</c>, which <c>b(1, 2)</c> says.
/// </summary>
[LydiusRule(
    "java/superfluous-eq-matcher",
    FindingKind.Sast,
    "eq for every argument",
    Severity.Info,
    "verify(a).b(eq(1), eq(2)), which b(1, 2) says.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6068",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class SuperfluousEqMatcherRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Args(node) is { Count: > 0 } args && args.All(a => J.Name(a) == "eq" && J.Args(a).Count == 1 && J.Receiver(a) is null or { Text: "ArgumentMatchers" or "Mockito" }) && J.Receiver(node) is { } receiver && (J.Name(receiver) == "verify" || node.Parent?.Parent is { } outer && J.Name(outer) is "when" or "given") ? At(node, "Without other matchers, plain values do the same.") : null;
}
