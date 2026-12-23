using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>module Name { … }</c>, the old word for <c>namespace</c>.
/// </summary>
[LydiusRule(
    "typescript/module-keyword",
    FindingKind.Sast,
    "module instead of namespace",
    Severity.Info,
    "module Name { … }, the old word for namespace.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4156",
    Group = "Style",
    IsCodeSmell = true)]
public sealed class ModuleKeywordRule() : TypeScriptNodeRule("module", "internal_module")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Children.FirstOrDefault()?.Kind == "module" && node.Field("name")?.Kind is "identifier" or "nested_identifier" ? At(node, "Write namespace; module now means a file.") : null;
}
