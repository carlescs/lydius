using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Error</c> is for problems of the JVM.
/// </summary>
[LydiusRule(
    "java/error-extended",
    FindingKind.Sast,
    "Class that extends Error",
    Severity.Low,
    "Error is for problems of the JVM.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1194",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class ErrorExtendedRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Superclass(node) is { } parent && node.Tree.IsAnyType(parent, "java.lang.Error", "java.lang.Throwable") ? At(parent, "Nobody catches Error. Extend Exception or RuntimeException.") : null;
}
