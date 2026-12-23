using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>matcher.group("name")</c> when the only pattern of the file has other names.
/// </summary>
[LydiusRule(
    "java/regex-named-group-missing",
    FindingKind.Sast,
    "Named group that the pattern does not have",
    Severity.High,
    "matcher.group(\"name\") when the only pattern of the file has other names.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5860",
    Group = "Regular expressions")]
public sealed class RegexNamedGroupMissingRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "group" && J.Text(J.Arg(node, 0)) is { } name && J.Is(J.Receiver(node), "java.util.regex.Matcher") && J.VariableOf(J.Receiver(node))?.Value is { } made && J.Name(made) == "matcher" && J.VariableOf(J.Receiver(made)) is { Value: { } compiled } && Regexes.Pattern(compiled) is { } pattern && RegexLint.Groups(pattern) is { } groups && !groups.Names.Contains(name, StringComparer.Ordinal) ? At(node, $"The pattern has no group called {name}, so this throws.") : null;
}
