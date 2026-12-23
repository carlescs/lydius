using System.Runtime.CompilerServices;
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
        if (node.Ancestors().LastOrDefault(Calls.IsFunction) is not { } outer || Ts.IsInTest(node) || node.Descendants().Any(d => d.Kind is "this" or "super" || d.Kind == "identifier" && d.Text == "arguments"))
        {
            return null;
        }

        var declared = Declared.GetValue(node.Tree, Declarations);
        var own = node.Field("name")!;
        return node.Descendants().Where(d => d.Kind is "identifier" or "shorthand_property_identifier").Select(d => d.Text).Distinct(StringComparer.Ordinal)
            .Any(n => n != own.Text && declared[n].Any(at => at >= outer.StartIndex && at < outer.EndIndex && (at < node.StartIndex || at >= node.EndIndex))) ? null : At(own, "It uses nothing of the function around it. Move it out.");
    }

    private static readonly ConditionalWeakTable<TsSyntaxTree, ILookup<string, int>> Declared = [];
    /// <summary>Where each name of the file is declared.</summary>
    private static ILookup<string, int> Declarations(TsSyntaxTree tree) => tree
        .Nodes("variable_declarator", "function_declaration", "generator_function_declaration", "class_declaration", "formal_parameters", "arrow_function", "for_in_statement", "catch_clause")
        .SelectMany(d => (d.Kind switch { "formal_parameters" => d, "arrow_function" or "catch_clause" => d.Field("parameter"), "for_in_statement" => d.Field("left"), _ => d.Field("name") }) is { } names ? names.Descendants().Prepend(names) : [])
        .Where(n => n.Kind is "identifier" or "type_identifier" or "shorthand_property_identifier_pattern").ToLookup(n => n.Text, n => n.StartIndex, StringComparer.Ordinal);
}
