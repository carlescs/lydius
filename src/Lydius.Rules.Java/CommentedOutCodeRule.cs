using System.Text.RegularExpressions;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Comments that hold Java statements instead of an explanation.
/// </summary>
[LydiusRule(
    "java/commented-out-code",
    FindingKind.Sast,
    "Commented-out code",
    Severity.Low,
    "Comments that hold Java statements instead of an explanation.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-125",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed partial class CommentedOutCodeRule() : JavaNodeRule("line_comment")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        !node.Text.StartsWith("///", StringComparison.Ordinal) && LooksLikeCode(node.Text[2..].Trim()) && !(node.Parent is { } parent && parent.Children.TakeWhile(c => !c.Equals(node)).LastOrDefault() is { Kind: "line_comment" } before && before.EndLine == node.StartLine - 1 && LooksLikeCode(before.Text[2..].Trim())) ? At(node, "Version control remembers old code. Remove it.") : null;

    private static bool LooksLikeCode(string text) => Statement().IsMatch(text);

    [GeneratedRegex(@"^(?:(?:return\b.*|throw new \w+\(.*\)|(?:\w+\.)*\w+\(.*\)|(?:[\w<>\[\]]+ )?[\w.\[\]]+ = [^=].*|import [\w.]+|break|continue);|(?:if|for|while) \(.*\) ?\{|\} else \{|(?:private|public|protected) .*[;{])$", RegexOptions.CultureInvariant)]
    private static partial Regex Statement();
}
