using System.Text.RegularExpressions;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>text.replaceAll("(a)", "$2")</c>: it throws.
/// </summary>
[LydiusRule(
    "java/replacement-group-missing",
    FindingKind.Sast,
    "Replacement for a group that does not exist",
    Severity.Medium,
    "text.replaceAll(\"(a)\", \"$2\"): it throws.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6328",
    Group = "Regular expressions")]
public sealed partial class ReplacementGroupMissingRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "replaceAll" or "replaceFirst" && Regexes.Pattern(node) is { } pattern && J.Text(J.Arg(node, 1)) is { } replacement && RegexLint.Groups(pattern) is { } groups && Reference().Matches(replacement).Select(m => m.Groups[1].Value[0] - '0').FirstOrDefault(n => n > groups.Count) is > 0 and var missing ? At(node, $"The pattern has {groups.Count} groups, so ${missing} makes this throw.") : null;

    [GeneratedRegex(@"(?<!\\)\$([1-9])", RegexOptions.CultureInvariant)]
    private static partial Regex Reference();
}
