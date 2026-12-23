using System.Text.RegularExpressions;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>(a)\2</c> in a pattern: the second group is not there.
/// </summary>
[LydiusRule(
    "java/regex-group-missing",
    FindingKind.Sast,
    "Reference to a group that does not exist",
    Severity.High,
    "(a)\\2 in a pattern: the second group is not there.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6001",
    Group = "Regular expressions")]
public sealed partial class RegexGroupMissingRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Regexes.Pattern(node) is { } pattern && RegexLint.Groups(pattern) is { } groups && Reference().Matches(pattern).Select(m => m.Groups[1].Value[0] - '0').FirstOrDefault(n => n > groups.Count) is > 0 and var missing ? At(node, $"The pattern has {groups.Count} groups, so \\{missing} matches nothing.") : null;

    [GeneratedRegex(@"(?<!\\)(?:\\\\)*\\([1-9])(?!\d)", RegexOptions.CultureInvariant)]
    private static partial Regex Reference();
}
