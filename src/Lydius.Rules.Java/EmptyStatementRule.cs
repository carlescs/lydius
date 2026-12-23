using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// A <c>;</c> on its own after another statement or a block.
/// </summary>
[LydiusRule(
    "java/empty-statement",
    FindingKind.Sast,
    "Empty statement",
    Severity.Low,
    "A ; on its own after another statement or a block.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1116",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class EmptyStatementRule() : JavaNodeRule("block", "class_body", "program")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Children.FirstOrDefault(c => c.Kind == ";") is { } empty ? At(empty, "This does nothing. Remove it.") : null;
}
