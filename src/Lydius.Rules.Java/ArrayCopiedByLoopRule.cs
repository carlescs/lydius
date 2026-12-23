using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>for (int i…) { b[i] = a[i]; }</c> and <c>for (x : a) { list.add(x); }</c>.
/// </summary>
[LydiusRule(
    "java/array-copied-by-loop",
    FindingKind.Sast,
    "Array or list copied in a loop",
    Severity.Info,
    "for (int i…) { b[i] = a[i]; } and for (x : a) { list.add(x); }.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3012",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class ArrayCopiedByLoopRule() : JavaNodeRule("for_statement", "enhanced_for_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Expression(J.Only(node.Field("body"))) is { } only && (node.Kind == "for_statement" ? only is { Kind: "assignment_expression" } && J.Op(only) == "=" && only.Field("left") is { Kind: "array_access" } to && only.Field("right") is { Kind: "array_access" } from && to.Field("index") is { Kind: "identifier" } index && J.Same(index, from.Field("index")) && node.Field("init")?.Text.Contains($"{index.Text} =", StringComparison.Ordinal) == true
            : J.Name(only) == "add" && J.Args(only) is [{ } added] && added.Text == node.Field("name")?.Text && J.IsCollection(J.Receiver(only)) && (J.IsCollection(node.Field("value")) || J.IsArray(node.Field("value")))))
        {
            return At(node, node.Kind == "for_statement" ? "Use System.arraycopy or Arrays.copyOf." : "Use addAll, or Collections.addAll for an array.");
        }

        return null;
    }
}
