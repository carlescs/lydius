using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>assert list.remove(x)</c> and <c>assert i++ &lt; 3</c>: without <c>-ea</c> the change does not happen.
/// </summary>
[LydiusRule(
    "java/assert-with-side-effect",
    FindingKind.Sast,
    "assert that changes something",
    Severity.Medium,
    "assert list.remove(x) and assert i++ < 3: without -ea the change does not happen.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3346",
    Group = "Reliability")]
public sealed class AssertWithSideEffectRule() : JavaNodeRule("assert_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Descendants().Any(n => n.Kind is "assignment_expression" or "update_expression" || J.Name(n) is "remove" or "add" or "delete" or "put" or "removeAll" or "addAll" or "createNewFile" or "retainAll") ? At(node, "Without -ea none of this runs. Do it before, and assert the result.") : null;
}
