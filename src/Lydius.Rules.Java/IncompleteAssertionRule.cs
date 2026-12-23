using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>assertThat(x);</c>, <c>verify(mock);</c> and <c>when(x);</c> as statements.
/// </summary>
[LydiusRule(
    "java/incomplete-assertion",
    FindingKind.Sast,
    "Assertion that checks nothing",
    Severity.Medium,
    "assertThat(x);, verify(mock); and when(x); as statements.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2970",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class IncompleteAssertionRule() : JavaNodeRule("expression_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Expression(node) is { Kind: "method_invocation" } call && (J.Receiver(call) is null || J.Receiver(call)?.Text is "Assertions" or "Mockito" or "Truth") && J.Name(call) is "assertThat" or "verify" or "when" or "given" or "assertWithMessage" && J.Args(call).Count is 1 or 2 && !(J.Name(call) == "assertThat" && J.Args(call).Count == 2) && !(J.Methods(node.Tree, J.Name(call)).Count > 0) && J.HasTests(node.Tree) ? At(node, $"{J.Name(call)} alone checks nothing. Add what you expect: {(J.Name(call) switch { "assertThat" => ".isEqualTo(…)", "verify" => ".method(…)", _ => ".thenReturn(…)" })}.") : null;
}
