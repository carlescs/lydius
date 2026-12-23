using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Pattern.compile</c> with a constant in a method, or <c>matches</c>/<c>replaceAll</c> with one in a loop.
/// </summary>
[LydiusRule(
    "java/regex-in-loop",
    FindingKind.Sast,
    "Regex compiled each time",
    Severity.Low,
    "Pattern.compile with a constant in a method, or matches/replaceAll with one in a loop.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4248",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class RegexInLoopRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Method(node) is { Kind: "method_declaration" } method && method.Field("name")?.Text != "main" && !J.IsInTest(node) && (J.IsStaticCall(node, "java.util.regex.Pattern", "compile") && J.Text(J.Arg(node, 0)) is not null || Regexes.Pattern(node) is { Length: > 2 } && J.Name(node) is "matches" or "replaceAll" or "replaceFirst" && node.Ancestors().TakeWhile(a => !a.Equals(method)).Any(J.IsLoop)) ? At(node, "The regex is compiled each time. Keep a static final Pattern.") : null;
}
