using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>for (; a;)</c>, which is <c>while (a)</c>.
/// </summary>
[LydiusRule(
    "java/for-as-while",
    FindingKind.Sast,
    "for with only a condition",
    Severity.Low,
    "for (; a;), which is while (a).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1264",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ForAsWhileRule() : JavaNodeRule("for_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("init") is null && node.Field("update") is null && node.Field("condition") is not null ? At(node, "Write while.") : null;
}
