using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Angular classes with <c>ngOnInit</c>, <c>ngOnDestroy</c>… that do not say <c>implements OnInit</c>: a typing
/// mistake goes unnoticed.
/// </summary>
[LydiusRule(
    "typescript/missing-lifecycle-interface",
    FindingKind.Sast,
    "Lifecycle method without its interface",
    Severity.Info,
    "Angular classes with ngOnInit, ngOnDestroy… that do not say implements OnInit: a typing mistake goes unnoticed.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7655",
    Group = "Angular",
    IsCodeSmell = true)]
public sealed class MissingLifecycleInterfaceRule() : TypeScriptNodeRule("method_definition")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Angular.Hooks.GetValueOrDefault(node.Field("name")?.Text ?? string.Empty) is { } contract && node.Parent?.Parent is { } type && Angular.IsDecorated(type) && !type.NamedChildren.Any(c => c.Kind == "class_heritage" && (c.Text.Contains(contract, StringComparison.Ordinal) || c.Text.Contains("extends", StringComparison.Ordinal))) ? At(node.Field("name")!, $"Write implements {contract}, so the compiler checks the name.") : null;
}
