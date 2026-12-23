using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Functions declared in another one that use none of its variables: they are made anew on each call.
/// </summary>
[LydiusRule(
    "typescript/needlessly-nested-function",
    FindingKind.Sast,
    "Nested function that uses nothing around it",
    Severity.Info,
    "Functions declared in another one that use none of its variables: they are made anew on each call.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7721",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class NeedlesslyNestedFunctionRule() : TypeScriptNodeRule("function_declaration")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Ancestors().FirstOrDefault(Calls.IsFunction) is not { } outer || Ts.IsInTest(node) || node.Descendants().Any(d => d.Kind is "this" or "super" || d.Kind == "identifier" && d.Text == "arguments"))
        {
            return null;
        }

        var outside = node.Ancestors().Where(Calls.IsFunction).SelectMany(f => f.Descendants()).Where(d => d.Kind is "identifier" or "shorthand_property_identifier_pattern" && !Contains(node, d)
            && d.Ancestors().TakeWhile(a => !a.Equals(outer)).Any(a => a.Kind is "variable_declarator" or "formal_parameters" or "function_declaration" or "class_declaration" or "for_in_statement" or "catch_clause")).Select(d => d.Text).ToHashSet(StringComparer.Ordinal);
        outside.UnionWith(node.Ancestors().Where(Calls.IsFunction).SelectMany(Ts.Parameters).SelectMany(p => p.Descendants().Prepend(p)).Select(p => p.Text));
        outside.Remove(node.Field("name")!.Text);
        return node.Descendants().Any(d => d.Kind is "identifier" or "shorthand_property_identifier" && outside.Contains(d.Text)) ? null : At(node.Field("name")!, "It uses nothing of the function around it. Move it out.");
    }

    private static bool Contains(TsNode outer, TsNode inner) => inner.StartIndex >= outer.StartIndex && inner.EndIndex <= outer.EndIndex;
}
