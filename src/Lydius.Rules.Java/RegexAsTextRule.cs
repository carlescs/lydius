using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>"a.b".split(".")</c> and <c>replaceAll(".", "")</c>: the dot is any character, so nothing is left.
/// </summary>
[LydiusRule(
    "java/regex-as-text",
    FindingKind.Sast,
    "Dot or pipe where a text was meant",
    Severity.Medium,
    "\"a.b\".split(\".\") and replaceAll(\".\", \"\"): the dot is any character, so nothing is left.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2639",
    Group = "Reliability")]
public sealed class RegexAsTextRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "split" or "replaceAll" or "replaceFirst" && J.Text(J.Arg(node, 0)) is ("." or "|") and var text && J.Name(node) switch { "split" => J.Args(node).Count < 3, _ => J.Args(node).Count == 2 } ? At(node, $"This is a regular expression, in which {text} is no plain text. Write \"\\\\{text}\", or use replace.") : null;
}
