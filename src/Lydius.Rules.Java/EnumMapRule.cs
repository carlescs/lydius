using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>HashMap</c> and <c>HashSet</c> with keys of an enum of the same file: <c>EnumMap</c> and <c>EnumSet</c> are
/// smaller and faster.
/// </summary>
[LydiusRule(
    "java/enum-map",
    FindingKind.Sast,
    "Map or set of enum values",
    Severity.Info,
    "HashMap and HashSet with keys of an enum of the same file: EnumMap and EnumSet are smaller and faster.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1640",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class EnumMapRule() : JavaNodeRule("object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.IsNew(node, "java.util.HashMap", "java.util.HashSet") && J.Args(node).Count == 0 && (node.Field("type") is { Kind: "generic_type" } type && type.NamedChildren.Last().NamedChildren.Any() ? type : node.Parent?.Parent?.Field("type")) is { Kind: "generic_type" } typed && J.Simple(typed.NamedChildren.Last().NamedChildren.FirstOrDefault()) is { Length: > 0 } key && node.Tree.Nodes("enum_declaration").Any(e => e.Field("name")?.Text == key))
        {
            return At(node, J.Simple(node.Field("type")) == "HashMap" ? $"Use new EnumMap<>({key}.class)." : $"Use EnumSet.noneOf({key}.class).");
        }

        return null;
    }
}
