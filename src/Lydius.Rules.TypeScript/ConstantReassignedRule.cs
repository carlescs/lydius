using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Assignments to a <c>const</c> or an imported name: they throw a <c>TypeError</c>.
/// </summary>
[LydiusRule(
    "typescript/constant-reassigned",
    FindingKind.Sast,
    "Constant given a new value",
    Severity.High,
    "Assignments to a const or an imported name: they throw a TypeError.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3500",
    Group = "Reliability")]
public sealed class ConstantReassignedRule() : TypeScriptNodeRule("assignment_expression", "augmented_assignment_expression", "update_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        (node.Field("left") ?? node.Field("argument")) is { Kind: "identifier" } name && (Constants.GetValue(node.Tree, Find).Contains(name.Text)) ? At(node, $"{name.Text} is a constant, so this throws a TypeError. Use let, or another variable.") : null;

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TsSyntaxTree, HashSet<string>> Constants = [];

    private static HashSet<string> Find(TsSyntaxTree tree)
    {
        var declared = tree.Nodes("lexical_declaration").Where(d => d.Children.FirstOrDefault()?.Kind == "const" && d.Parent?.Kind == "program")
            .SelectMany(d => d.NamedChildren).Where(d => d.Kind == "variable_declarator").Select(d => d.Field("name")).Where(n => n?.Kind == "identifier").Select(n => n!.Text)
            .Concat(tree.Nodes("import_specifier").Select(s => (s.Field("alias") ?? s.Field("name"))?.Text ?? string.Empty));
        return declared.Where(n => Ts.Declared(tree, n).Count <= 1 && !IsParameter(tree, n)).ToHashSet(StringComparer.Ordinal);
    }

    private static bool IsParameter(TsSyntaxTree tree, string name) => tree.Nodes("formal_parameters", "arrow_function", "catch_clause", "for_in_statement", "object_pattern", "array_pattern", "function_declaration", "class_declaration")
        .Any(p => p.Kind is "function_declaration" or "class_declaration" ? p.Field("name")?.Text == name
            : p.Kind == "arrow_function" ? p.Field("parameter")?.Text == name
            : p.Kind == "catch_clause" ? p.Field("parameter")?.Text == name
            : p.Kind == "for_in_statement" ? p.Field("left")?.Text == name
            : p.Descendants("identifier").Concat(p.Descendants("shorthand_property_identifier_pattern")).Any(i => i.Text == name));
}
