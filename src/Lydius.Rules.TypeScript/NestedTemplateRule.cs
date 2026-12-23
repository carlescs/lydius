using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Template literals with values inside the <c>${…}</c> of another.
/// </summary>
[LydiusRule(
    "typescript/nested-template",
    FindingKind.Sast,
    "Template literal in a template literal",
    Severity.Low,
    "Template literals with values inside the ${…} of another.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4624",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class NestedTemplateRule() : TypeScriptNodeRule("template_string")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.NamedChildren.Any(c => c.Kind == "template_substitution") && node.Ancestors().TakeWhile(a => !Calls.IsFunction(a) && a.Kind is not ("arguments" or "ternary_expression" or "jsx_expression")).Any(a => a.Kind == "template_string") ? At(node, "Give the inner text a name first.") : null;
}
