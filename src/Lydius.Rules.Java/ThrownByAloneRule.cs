using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Any exception passes, even a <c>NullPointerException</c> of the test itself.
/// </summary>
[LydiusRule(
    "java/thrown-by-alone",
    FindingKind.Sast,
    "assertThatThrownBy without a check of the exception",
    Severity.Low,
    "Any exception passes, even a NullPointerException of the test itself.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5958",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class ThrownByAloneRule() : JavaNodeRule("expression_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Expression(node) is { Kind: "method_invocation" } call && J.Name(call) is "assertThatThrownBy" or "assertThatException" or "catchThrowable" ? At(node, "Any exception passes, even one by accident. Add isInstanceOf(…).") : null;
}
