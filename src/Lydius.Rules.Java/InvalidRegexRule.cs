using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Constant patterns of <c>Pattern.compile</c>, <c>matches</c>, <c>replaceAll</c> and <c>split</c> with a syntax
/// error: the call throws.
/// </summary>
[LydiusRule(
    "java/invalid-regex",
    FindingKind.Sast,
    "Regular expression that does not compile",
    Severity.High,
    "Constant patterns of Pattern.compile, matches, replaceAll and split with a syntax error: the call throws.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5856",
    Group = "Regular expressions")]
public sealed class InvalidRegexRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Regexes.Problem(node, RegexIssue.Invalid) is { } problem ? At(node, $"This throws: {problem.Text}") : null;
}
