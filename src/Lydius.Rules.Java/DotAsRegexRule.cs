using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>text.split(".")</c> and <c>replaceAll(".", "")</c>: a dot matches every character.
/// </summary>
[LydiusRule(
    "java/dot-as-regex",
    FindingKind.Sast,
    "Dot taken as a regular expression",
    Severity.High,
    "text.split(\".\") and replaceAll(\".\", \"\"): a dot matches every character.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9353",
    Group = "Reliability")]
public sealed class DotAsRegexRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is ("split" or "replaceAll" or "replaceFirst") and var name && J.Arg(node, 0) is { } pattern && J.Text(pattern) is "." or "|" or "||" && (name != "split" || J.Args(node).Count < 3) ? At(pattern, "This is a regular expression, where . is any character and | an empty choice. Escape it: \"\\\\.\".") : null;
}
