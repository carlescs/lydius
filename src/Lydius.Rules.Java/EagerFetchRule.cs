using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>fetch = FetchType.EAGER</c>.
/// </summary>
[LydiusRule(
    "java/eager-fetch",
    FindingKind.Sast,
    "Relation that is always loaded",
    Severity.Low,
    "fetch = FetchType.EAGER.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6904",
    Group = "Persistence",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class EagerFetchRule() : JavaNodeRule("element_value_pair")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("key")?.Text == "fetch" && node.Field("value")?.Text.EndsWith("EAGER", StringComparison.Ordinal) == true ? At(node, "Every query loads this too. Use LAZY, and join where needed.") : null;
}
