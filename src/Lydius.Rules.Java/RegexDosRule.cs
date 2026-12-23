using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Constant regexes with a nested quantifier, such as <c>(a+)+</c> or <c>^(\w+\s?)*$</c>: a crafted text keeps them
/// busy for years.
/// </summary>
[LydiusRule(
    "java/regex-dos",
    FindingKind.Sast,
    "Regular expression denial of service",
    Severity.Medium,
    "Constant regexes with a nested quantifier, such as (a+)+ or ^(\\w+\\s?)*$: a crafted text keeps them busy for years.",
    HelpUri = "https://cwe.mitre.org/data/definitions/1333.html",
    Group = "Denial of service",
    IsSecurityHotspot = true)]
public sealed class RegexDosRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Regexes.Pattern(node) is { } pattern && !pattern.Contains("++", StringComparison.Ordinal) && !pattern.Contains("*+", StringComparison.Ordinal) && RegexPattern.NestedQuantifier(pattern) is { } part ? At(node, $"{part} repeats a repetition, so a crafted text can take years (CWE-1333). Make the parts exclude each other, or use possessive quantifiers (a++).") : null;
}
