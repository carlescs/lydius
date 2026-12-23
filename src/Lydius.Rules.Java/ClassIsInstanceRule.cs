using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>A.class.isInstance(b)</c>.
/// </summary>
[LydiusRule(
    "java/class-is-instance",
    FindingKind.Sast,
    "isInstance with a fixed class",
    Severity.Info,
    "A.class.isInstance(b).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6202",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ClassIsInstanceRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "isInstance" && J.Receiver(node)?.Kind == "class_literal" && J.Args(node).Count == 1 ? At(node, "Write b instanceof A.") : null;
}
