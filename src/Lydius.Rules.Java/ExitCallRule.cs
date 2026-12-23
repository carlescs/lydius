using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>System.exit</c>, <c>Runtime.exit</c> and <c>halt</c> outside <c>main</c>.
/// </summary>
[LydiusRule(
    "java/exit-call",
    FindingKind.Sast,
    "Program ended from within",
    Severity.Low,
    "System.exit, Runtime.exit and halt outside main.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1147",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ExitCallRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        (J.IsStaticCall(node, "java.lang.System", "exit") || J.Name(node) is "exit" or "halt" && J.Receiver(node) is { } receiver && J.Name(receiver) == "getRuntime") && !(J.Method(node)?.Field("name")?.Text == "main") && !J.Members(node.Ancestors().FirstOrDefault(a => a.Kind == "class_declaration")).Any(m => m.Field("name")?.Text == "main") ? At(node, "Nothing else gets a chance to finish, and tests cannot run this. Throw an exception.") : null;
}
