using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Comparable</c> classes that do not override <c>equals</c>.
/// </summary>
[LydiusRule(
    "java/comparable-without-equals",
    FindingKind.Sast,
    "compareTo without equals",
    Severity.Low,
    "Comparable classes that do not override equals.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1210",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ComparableWithoutEqualsRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Implements(node, "java.lang.Comparable") && J.MethodNamed(node, "compareTo", 1) is { } compare && J.MethodNamed(node, "equals", 1) is null ? At(compare.Field("name")!, "Sorted sets and hash sets then disagree on what is equal. Override equals.") : null;
}
