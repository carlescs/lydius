using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>"a\n" + "b\n"</c>: a text block (Java 15) shows the text as it is.
/// </summary>
[LydiusRule(
    "java/concatenated-lines",
    FindingKind.Sast,
    "Lines of text put together with +",
    Severity.Info,
    "\"a\\n\" + \"b\\n\": a text block (Java 15) shows the text as it is.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6126",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class ConcatenatedLinesRule() : JavaNodeRule("binary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Op(node) == "+" && node.Parent is not { Kind: "binary_expression" } && Parts(node) is { Count: > 1 } parts && parts.TrueForAll(p => p.Kind == "string_literal") && parts.SkipLast(1).All(p => p.Text.EndsWith("\\n\"", StringComparison.Ordinal)) ? At(node, "Write a text block: \"\"\"…\"\"\".") : null;

    private static List<JavaNode> Parts(JavaNode node)
    {
        var parts = new List<JavaNode>();
        var current = node;
        while (current is { Kind: "binary_expression" } && J.Op(current) == "+")
        {
            parts.Insert(0, current.Field("right")!);
            current = current.Field("left")!;
        }

        parts.Insert(0, current);
        return parts;
    }
}
