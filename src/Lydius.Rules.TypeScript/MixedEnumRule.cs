using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Enums where only some members have a value, or that mix texts and numbers (a value for the first one only is
/// fine).
/// </summary>
[LydiusRule(
    "typescript/mixed-enum",
    FindingKind.Sast,
    "Enum with some values set and some not",
    Severity.Low,
    "Enums where only some members have a value, or that mix texts and numbers (a value for the first one only is fine).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6572",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class MixedEnumRule() : TypeScriptNodeRule("enum_body")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        var members = node.NamedChildren.Where(c => c.Kind != "comment").ToList();
        var set = members.Where(m => m.Kind == "enum_assignment").ToList();
        var isMixed = set.Select(m => m.Field("value")?.Kind).Where(k => k is "string" or "number").Distinct().Count() > 1;
        if (isMixed)
        {
            return At(node.Parent!, "This mixes texts and numbers. Use one kind.");
        }

        return set.Count > 0 && set.Count < members.Count && !(set.Count == 1 && members[0].Equals(set[0])) ? At(node.Parent!, "Some members have a value and others count on from it. Set all, or none.") : null;
    }
}
