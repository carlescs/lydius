using System.Text.RegularExpressions;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>&lt;.+?&gt;</c>, which <c>&lt;[^&gt;]+&gt;</c> does without going back.
/// </summary>
[LydiusRule(
    "java/lazy-dot-before-delimiter",
    FindingKind.Sast,
    "Lazy dot instead of a class",
    Severity.Info,
    "<.+?>, which <[^>]+> does without going back.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5857",
    Group = "Regular expressions",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed partial class LazyDotBeforeDelimiterRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Regexes.Pattern(node) is { } pattern && Regex().Match(pattern) is { Success: true } match ? At(node, $"Write what may not come instead of the dot: [^{match.Groups[2].Value}]{match.Groups[1].Value}.") : null;

    [GeneratedRegex(@"(?<!\\)\.([*+])\?([^\\\[\](){}|?*+.$^])", RegexOptions.CultureInvariant)]
    private static partial Regex Regex();
}
