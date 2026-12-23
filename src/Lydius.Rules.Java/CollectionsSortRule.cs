using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Collections.sort(list)</c>, which <c>list.sort(null)</c> or <c>list.sort(comparator)</c> does.
/// </summary>
[LydiusRule(
    "java/collections-sort",
    FindingKind.Sast,
    "Collections.sort",
    Severity.Info,
    "Collections.sort(list), which list.sort(null) or list.sort(comparator) does.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9412",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class CollectionsSortRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsStaticCall(node, "java.util.Collections", "sort") ? At(node, "Lists have sort themselves.") : null;
}
