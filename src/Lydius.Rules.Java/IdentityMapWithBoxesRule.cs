using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>IdentityHashMap&lt;Integer, …&gt;</c> compares references, which differ for equal numbers.
/// </summary>
[LydiusRule(
    "java/identity-map-with-boxes",
    FindingKind.Sast,
    "IdentityHashMap with boxed or text keys",
    Severity.Medium,
    "IdentityHashMap<Integer, …> compares references, which differ for equal numbers.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9401",
    Group = "Reliability")]
public sealed class IdentityMapWithBoxesRule() : JavaNodeRule("object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.IsNew(node, "java.util.IdentityHashMap") && (node.Field("type") is { Kind: "generic_type" } type && type.NamedChildren.Last().NamedChildren.Any() ? type : node.Parent?.Parent?.Field("type")) is { Kind: "generic_type" } typed && J.Simple(typed.NamedChildren.Last().NamedChildren.FirstOrDefault()) is "Integer" or "Long" or "String" or "Double" or "Character" or "Short")
        {
            return At(node, "Equal keys are not the same object, so they are not found. Use HashMap.");
        }

        return null;
    }
}
