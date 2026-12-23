using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Pattern.CASE_INSENSITIVE</c> with letters outside ASCII: without <c>UNICODE_CASE</c>, <c>É</c> does not match
/// <c>é</c>.
/// </summary>
[LydiusRule(
    "java/case-insensitive-unicode-regex",
    FindingKind.Sast,
    "Case-insensitive regex with other letters",
    Severity.Low,
    "Pattern.CASE_INSENSITIVE with letters outside ASCII: without UNICODE_CASE, É does not match é.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5866",
    Group = "Regular expressions")]
public sealed class CaseInsensitiveUnicodeRegexRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Regexes.Pattern(node) is { } pattern && Regexes.Flags(node) is { } flags && flags.Contains("CASE_INSENSITIVE", StringComparison.Ordinal) && !flags.Contains("UNICODE", StringComparison.Ordinal) && pattern.Any(c => c > 127 && char.IsLetter(c)) ? At(node, "Only ASCII letters ignore case. Add Pattern.UNICODE_CASE.") : null;
}
