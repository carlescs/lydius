using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Loops whose body always ends with <c>return</c>, <c>throw</c> or <c>break</c>.
/// </summary>
[LydiusRule(
    "java/single-iteration-loop",
    FindingKind.Sast,
    "Loop that runs at most once",
    Severity.Medium,
    "Loops whose body always ends with return, throw or break.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1751",
    Group = "Reliability")]
public sealed class SingleIterationLoopRule() : JavaNodeRule("for_statement", "while_statement", "do_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Statements(node.Field("body")) is [.., { Kind: "return_statement" or "throw_statement" or "break_statement" } last] && !J.Own(node.Field("body")!).Any(n => n.Kind == "continue_statement") && !(node.Kind == "for_statement" && node.Field("update") is null) && !(node.Kind == "while_statement" && node.Field("condition")!.Descendants("method_invocation").Any(c => J.Name(c) is "hasNext" or "next" or "hasMoreElements"))
            ? At(last, "The loop never comes to a second round. Use an if, or put this in one.") : null;
}
