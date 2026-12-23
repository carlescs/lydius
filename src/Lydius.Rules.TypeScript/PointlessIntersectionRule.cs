using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>T &amp; any</c>, <c>T &amp; null</c>…: the result is not a useful type.
/// </summary>
[LydiusRule(
    "typescript/pointless-intersection",
    FindingKind.Sast,
    "Intersection with any, null or never",
    Severity.Low,
    "T & any, T & null…: the result is not a useful type.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4335",
    Group = "Reliability")]
public sealed class PointlessIntersectionRule() : TypeScriptNodeRule("intersection_type")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.NamedChildren.FirstOrDefault(t => t.Text is "any" or "never" or "null" or "undefined") is { } part ? At(part, $"Everything & {part.Text} is {part.Text}. Write | if one or the other was meant.") : null;
}
