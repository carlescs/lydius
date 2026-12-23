using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Public types, and public methods that do not override, without a <c>/** … */</c> comment.
/// </summary>
[LydiusRule(
    "java/missing-javadoc",
    FindingKind.Sast,
    "Public class or method without Javadoc",
    Severity.Info,
    "Public types, and public methods that do not override, without a /** … */ comment.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1176",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class MissingJavadocRule() : JavaNodeRule("class_declaration", "interface_declaration", "method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Has(node, "public") && !(J.Annotation(node, "Override", "Test", "ParameterizedTest", "Bean") is not null) && !(node.Kind == "method_declaration" && (node.Field("name")!.Text is ['g' or 's', 'e', 't', ..] || J.Owner(node) is { } owner && !J.Has(owner, "public"))) && node.Parent is { } parent && parent.Children.LastOrDefault(c => c.EndIndex <= node.StartIndex) is var before && !(before is { Kind: "block_comment" } && before.Text.StartsWith("/**", StringComparison.Ordinal)) ? At(node.Field("name")!, "Say what it is for, and what callers must know.") : null;
}
