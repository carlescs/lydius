using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>@Pipe</c> classes that do not implement <c>PipeTransform</c>: a wrong <c>transform</c> is only noticed at run
/// time.
/// </summary>
[LydiusRule(
    "typescript/pipe-without-interface",
    FindingKind.Sast,
    "Pipe without PipeTransform",
    Severity.Low,
    "@Pipe classes that do not implement PipeTransform: a wrong transform is only noticed at run time.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7656",
    Group = "Angular",
    IsCodeSmell = true)]
public sealed class PipeWithoutInterfaceRule() : TypeScriptNodeRule("class_declaration")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Decorator(node, "Pipe") is not null && !node.NamedChildren.Any(c => c.Kind == "class_heritage" && (c.Text.Contains("PipeTransform", StringComparison.Ordinal) || c.Text.Contains("extends", StringComparison.Ordinal))) ? At(node.Field("name") ?? node, "Write implements PipeTransform, so the compiler checks transform.") : null;
}
