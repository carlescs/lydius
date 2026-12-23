using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>standalone: false</c> in components, directives and pipes.
/// </summary>
[LydiusRule(
    "typescript/not-standalone",
    FindingKind.Sast,
    "Component that is not standalone",
    Severity.Low,
    "standalone: false in components, directives and pipes.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7648",
    Group = "Angular",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class NotStandaloneRule() : TypeScriptNodeRule("pair")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("key")?.Text == "standalone" && node.Field("value")?.Kind == "false" && node.Ancestors().Any(a => a.Kind == "decorator") ? At(node, "Standalone components need no module. Leave this out, and import what the template uses.") : null;
}
