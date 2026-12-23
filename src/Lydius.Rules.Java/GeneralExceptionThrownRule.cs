using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>throw new Exception(…)</c>, <c>RuntimeException</c>, <c>Error</c> or <c>Throwable</c>.
/// </summary>
[LydiusRule(
    "java/general-exception-thrown",
    FindingKind.Sast,
    "General exception thrown",
    Severity.Low,
    "throw new Exception(…), RuntimeException, Error or Throwable.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-112",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class GeneralExceptionThrownRule() : JavaNodeRule("throw_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.FirstOrDefault() is { } thrown && J.IsNew(thrown, "java.lang.Exception", "java.lang.RuntimeException", "java.lang.Error", "java.lang.Throwable") && !J.IsInTest(node) ? At(node, "Callers can only catch everything. Throw a type that says what went wrong.") : null;
}
