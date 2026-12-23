using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@Value("${a")</c> and <c>@Value("#{b")</c> without the closing brace.
/// </summary>
[LydiusRule(
    "java/invalid-spel",
    FindingKind.Sast,
    "Spring expression that does not end",
    Severity.High,
    "@Value(\"${a\") and @Value(\"#{b\") without the closing brace.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6857",
    Group = "Spring")]
public sealed class InvalidSpelRule() : JavaNodeRule("annotation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.AnnotationName(node) == "Value" && J.Text(J.Element(node, "value")) is { } text && (text.Contains("${", StringComparison.Ordinal) || text.Contains("#{", StringComparison.Ordinal)) && text.Count(c => c == '{') != text.Count(c => c == '}') ? At(node, "The braces do not match, so the application does not start.") : null;
}
