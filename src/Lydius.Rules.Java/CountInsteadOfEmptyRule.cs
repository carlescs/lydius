using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>list.size() == 0</c> and <c>text.length() == 0</c>, which <c>isEmpty()</c> says.
/// </summary>
[LydiusRule(
    "java/count-instead-of-empty",
    FindingKind.Sast,
    "size compared with zero",
    Severity.Info,
    "list.size() == 0 and text.length() == 0, which isEmpty() says.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1155",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class CountInsteadOfEmptyRule() : JavaNodeRule("binary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Op(node) is "==" or "!=" or ">" && J.Integer(node.Field("right")) == 0 && node.Field("left") is { } left && J.Args(left).Count == 0 && J.Receiver(left) is { } receiver && (J.Name(left) == "size" && (J.IsCollection(receiver) || J.IsMap(receiver)) || J.Name(left) == "length" && J.IsString(receiver)) || J.Op(node) is "==" && IsEmptyText(node) ? At(node, "isEmpty() says what is meant.") : null;

    private static bool IsEmptyText(JavaNode node) => J.Integer(node.Field("left")) == 0 && node.Field("right") is { } right && J.Name(right) == "size" && J.IsCollection(J.Receiver(right));
}
