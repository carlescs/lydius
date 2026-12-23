using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>const self = this;</c>: arrow functions keep <c>this</c> themselves.
/// </summary>
[LydiusRule(
    "typescript/this-alias",
    FindingKind.Sast,
    "this kept in a variable",
    Severity.Info,
    "const self = this;: arrow functions keep this themselves.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4327",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ThisAliasRule() : TypeScriptNodeRule("variable_declarator")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("value")?.Kind == "this" && node.Field("name")?.Kind == "identifier" ? At(node, "Use arrow functions, which keep this.") : null;
}
