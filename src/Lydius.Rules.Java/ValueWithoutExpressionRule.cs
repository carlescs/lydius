using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@Value("app.name")</c> injects the text itself; <c>${app.name}</c> the property.
/// </summary>
[LydiusRule(
    "java/value-without-expression",
    FindingKind.Sast,
    "@Value without a property",
    Severity.Medium,
    "@Value(\"app.name\") injects the text itself; ${app.name} the property.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6804",
    Group = "Spring",
    IsCodeSmell = true)]
public sealed class ValueWithoutExpressionRule() : JavaNodeRule("annotation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.AnnotationName(node) == "Value" && J.Text(J.Element(node, "value")) is { } text && node.Tree.TypeImports.GetValueOrDefault("Value") != "lombok.Value" && text.Contains('.', StringComparison.Ordinal) && !text.Contains(' ', StringComparison.Ordinal) && !text.Contains("${", StringComparison.Ordinal) && !text.Contains("#{", StringComparison.Ordinal) && !text.StartsWith("classpath", StringComparison.Ordinal) && !text.Contains(':', StringComparison.Ordinal) && !double.TryParse(text, out _) ? At(node, "This injects the text itself. Write ${…} for the property.") : null;
}
