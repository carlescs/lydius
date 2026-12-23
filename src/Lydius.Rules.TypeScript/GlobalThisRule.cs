using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>this</c> outside of any function or class: <c>undefined</c> in modules, the global object in scripts.
/// </summary>
[LydiusRule(
    "typescript/global-this",
    FindingKind.Sast,
    "this at the top level of a module",
    Severity.Low,
    "this outside of any function or class: undefined in modules, the global object in scripts.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2990",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class GlobalThisRule() : TypeScriptNodeRule("this")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Tree.Nodes("import_statement", "export_statement").Any() && !node.Ancestors().Any(a => a.Kind is "function_declaration" or "function_expression" or "method_definition" or "class_body" or "generator_function" or "generator_function_declaration" or "class" or "object" or "public_field_definition" or "formal_parameters")
            ? At(node, "In a module this is undefined here. Use globalThis, or an exported variable.")
            : null;
}
