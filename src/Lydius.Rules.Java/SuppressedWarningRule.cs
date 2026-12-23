using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@SuppressWarnings</c> and comments with <c>NOSONAR</c>, <c>NOPMD</c> or <c>CHECKSTYLE:OFF</c>.
/// </summary>
[LydiusRule(
    "java/suppressed-warning",
    FindingKind.Sast,
    "Warning turned off",
    Severity.Info,
    "@SuppressWarnings and comments with NOSONAR, NOPMD or CHECKSTYLE:OFF.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1309",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class SuppressedWarningRule() : JavaNodeRule("annotation", "line_comment", "block_comment")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "annotation")
        {
            return J.AnnotationName(node) == "SuppressWarnings" ? At(node, "Check that this is still needed.") : null;
        }

        return node.Text.Contains("NOSONAR", StringComparison.Ordinal) || node.Text.Contains("NOPMD", StringComparison.Ordinal) || node.Text.Contains("CHECKSTYLE:OFF", StringComparison.Ordinal) ? At(node, "Check that this is still needed.") : null;
    }
}
