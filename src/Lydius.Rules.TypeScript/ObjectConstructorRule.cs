using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>new Object()</c> instead of <c>{}</c>.
/// </summary>
[LydiusRule(
    "typescript/object-constructor",
    FindingKind.Sast,
    "new Object()",
    Severity.Info,
    "new Object() instead of {}.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2428",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ObjectConstructorRule() : TypeScriptNodeRule("new_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("constructor")?.Text == "Object" && Ts.Args(node).Count == 0 ? At(node, "Write {}.") : null;
}
