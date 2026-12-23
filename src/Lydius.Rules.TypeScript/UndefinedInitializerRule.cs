using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>let a = undefined;</c>: it already is.
/// </summary>
[LydiusRule(
    "typescript/undefined-initializer",
    FindingKind.Sast,
    "Variable set to undefined",
    Severity.Info,
    "let a = undefined;: it already is.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6645",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class UndefinedInitializerRule() : TypeScriptNodeRule("variable_declarator")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("value") is { } value && value.Text == "undefined" && node.Parent?.Children.FirstOrDefault()?.Kind is "let" or "var" && node.Field("type") is null ? At(value, "Without a value it is undefined. Leave this out.") : null;
}
