using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Classes named <c>…Exception</c> that extend nothing.
/// </summary>
[LydiusRule(
    "java/misleading-exception-name",
    FindingKind.Sast,
    "Class named like an exception",
    Severity.Low,
    "Classes named …Exception that extend nothing.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2166",
    Group = "Naming",
    IsCodeSmell = true)]
public sealed class MisleadingExceptionNameRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { } name && name.Text.EndsWith("Exception", StringComparison.Ordinal) && J.Superclass(node) is null ? At(name, "Readers expect to throw this. Extend Exception, or rename it.") : null;
}
