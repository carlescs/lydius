using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>text.replaceAll("abc", "d")</c>: <c>replace</c> does the same without a regex.
/// </summary>
[LydiusRule(
    "java/replace-all-without-regex",
    FindingKind.Sast,
    "replaceAll without a regular expression",
    Severity.Info,
    "text.replaceAll(\"abc\", \"d\"): replace does the same without a regex.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5361",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class ReplaceAllWithoutRegexRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "replaceAll" && J.Args(node).Count == 2 && Regexes.Pattern(node) is { Length: > 0 } pattern && !pattern.Any(c => "\\^$.|?*+()[]{}".Contains(c, StringComparison.Ordinal)) && J.Text(J.Arg(node, 1)) is { } value && !value.Contains('$', StringComparison.Ordinal) && !value.Contains('\\', StringComparison.Ordinal) ? At(node, "No regular expression is needed here. Use replace, which also changes all of them.") : null;
}
