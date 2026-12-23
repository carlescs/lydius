using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>new IllegalStateException("…");</c> as a statement.
/// </summary>
[LydiusRule(
    "java/exception-not-thrown",
    FindingKind.Sast,
    "Exception created but not thrown",
    Severity.High,
    "new IllegalStateException(\"…\"); as a statement.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3984",
    Group = "Reliability")]
public sealed class ExceptionNotThrownRule() : JavaNodeRule("expression_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Expression(node) is { Kind: "object_creation_expression" } created && J.Simple(created.Field("type")) is { } name && (name.EndsWith("Exception", StringComparison.Ordinal) || name.EndsWith("Error", StringComparison.Ordinal)) ? At(node, "The exception is made and forgotten. Write throw before it.") : null;
}
