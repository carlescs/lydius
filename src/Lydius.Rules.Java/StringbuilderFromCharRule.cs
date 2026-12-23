using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>new StringBuilder('a')</c> sets the capacity to 97 instead of adding the letter.
/// </summary>
[LydiusRule(
    "java/stringbuilder-from-char",
    FindingKind.Sast,
    "StringBuilder created with a character",
    Severity.High,
    "new StringBuilder('a') sets the capacity to 97 instead of adding the letter.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1317",
    Group = "Reliability")]
public sealed class StringbuilderFromCharRule() : JavaNodeRule("object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsNew(node, "java.lang.StringBuilder", "java.lang.StringBuffer") && J.Args(node) is [{ } only] && J.Primitive(only) == "char" ? At(node, "The character is taken as the capacity. Use double quotes.") : null;
}
