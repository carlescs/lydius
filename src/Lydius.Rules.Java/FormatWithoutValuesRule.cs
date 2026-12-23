using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>String.format("text")</c> and <c>printf</c> or <c>log.info(String.format(…))</c> where nothing is filled in.
/// </summary>
[LydiusRule(
    "java/format-without-values",
    FindingKind.Sast,
    "String.format without values",
    Severity.Low,
    "String.format(\"text\") and printf or log.info(String.format(…)) where nothing is filled in.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9397",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class FormatWithoutValuesRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsStaticCall(node, "java.lang.String", "format") && J.Args(node) is [{ Kind: "string_literal" } text] && !text.Text.Contains('%', StringComparison.Ordinal) || J.IsStaticCall(node, "java.lang.String", "format") && J.Args(node) is [{ } format, _, ..] && J.Text(format) is { } constant && !constant.Contains('%', StringComparison.Ordinal) ? At(node, "The text has no place for values. Use the text itself, or add %s.") : null;
}
