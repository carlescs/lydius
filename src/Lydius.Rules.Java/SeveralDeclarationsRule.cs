using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>int a, b;</c>.
/// </summary>
[LydiusRule(
    "java/several-declarations",
    FindingKind.Sast,
    "Several variables in one declaration",
    Severity.Info,
    "int a, b;.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1659",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class SeveralDeclarationsRule() : JavaNodeRule("local_variable_declaration", "field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Fields("declarator").Count() > 1 && node.Parent?.Kind != "for_statement" ? At(node, "Declare each on a line of its own.") : null;
}
