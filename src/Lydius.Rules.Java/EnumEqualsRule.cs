using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Color.RED.equals(a)</c> for an enum of the same file.
/// </summary>
[LydiusRule(
    "java/enum-equals",
    FindingKind.Sast,
    "Enum values compared with equals",
    Severity.Info,
    "Color.RED.equals(a) for an enum of the same file.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4551",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class EnumEqualsRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "equals" && J.Args(node) is [{ } other] && node.Tree.Nodes("enum_declaration").Select(e => e.Field("name")!.Text).ToHashSet(StringComparer.Ordinal) is { Count: > 0 } enums && (IsConstant(J.Receiver(node), enums) || IsConstant(other, enums)) ? At(node, "== is safe for null, and the compiler checks the types.") : null;

    private static bool IsConstant(JavaNode? node, HashSet<string> enums) => node is { Kind: "field_access" } && enums.Contains(node.Field("object")!.Text);
}
