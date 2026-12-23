using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Old synchronized classes: <c>ArrayList</c>, <c>HashMap</c>, <c>ArrayDeque</c> and <c>StringBuilder</c> are faster.
/// </summary>
[LydiusRule(
    "java/old-collection",
    FindingKind.Sast,
    "Vector, Hashtable, Stack or StringBuffer",
    Severity.Low,
    "Old synchronized classes: ArrayList, HashMap, ArrayDeque and StringBuilder are faster.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1149",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class OldCollectionRule() : JavaNodeRule("object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        (J.IsNew(node, "java.util.Vector", "java.util.Hashtable", "java.util.Stack") || J.IsNew(node, "java.lang.StringBuffer") && node.Parent?.Parent?.Kind == "local_variable_declaration" && !(J.Method(node)?.Text.Contains("appendReplacement", StringComparison.Ordinal) ?? false)) && J.Outer(node) is not { Kind: "argument_list" } ? At(node, $"Each call takes a lock. Use {(J.Simple(node.Field("type")) switch { "Vector" => "ArrayList", "Hashtable" => "HashMap", "Stack" => "ArrayDeque", _ => "StringBuilder" })}.") : null;
}
