using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Collections.EMPTY_LIST</c>, <c>EMPTY_MAP</c> and <c>EMPTY_SET</c>.
/// </summary>
[LydiusRule(
    "java/raw-empty-collection",
    FindingKind.Sast,
    "Untyped empty collection",
    Severity.Info,
    "Collections.EMPTY_LIST, EMPTY_MAP and EMPTY_SET.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1596",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RawEmptyCollectionRule() : JavaNodeRule("field_access")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Text is "Collections.EMPTY_LIST" or "Collections.EMPTY_MAP" or "Collections.EMPTY_SET" ? At(node, "It has no element type. Use List.of(), Map.of() or Set.of().") : null;
}
