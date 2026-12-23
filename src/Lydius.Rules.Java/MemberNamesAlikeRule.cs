using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Two methods, or a method and a field of another kind, whose names differ only in capital letters.
/// </summary>
[LydiusRule(
    "java/member-names-alike",
    FindingKind.Sast,
    "Members that differ only in capitals",
    Severity.Low,
    "Two methods, or a method and a field of another kind, whose names differ only in capital letters.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1845",
    Group = "Naming",
    IsCodeSmell = true)]
public sealed class MemberNamesAlikeRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { } name && J.Members(J.Owner(node)).TakeWhile(m => !m.Equals(node)).FirstOrDefault(m => m.Kind == "method_declaration" && m.Field("name") is { } other && other.Text != name.Text && string.Equals(other.Text, name.Text, StringComparison.OrdinalIgnoreCase)) is { } alike ? At(name, $"Easily confused with {alike.Field("name")!.Text}. Rename one.") : null;
}
