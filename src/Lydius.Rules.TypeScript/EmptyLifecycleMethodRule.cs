using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>ngOnInit() {}</c> and other hooks without statements.
/// </summary>
[LydiusRule(
    "typescript/empty-lifecycle-method",
    FindingKind.Sast,
    "Empty Angular lifecycle method",
    Severity.Info,
    "ngOnInit() {} and other hooks without statements.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7647",
    Group = "Angular",
    IsCodeSmell = true)]
public sealed class EmptyLifecycleMethodRule() : TypeScriptNodeRule("method_definition")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Angular.Hooks.ContainsKey(node.Field("name")?.Text ?? string.Empty) && node.Field("body") is { } body && Ts.Statements(body).Count == 0 && Angular.IsDecorated(node.Parent?.Parent) ? At(node.Field("name")!, "Angular calls this for nothing. Remove it.") : null;
}
