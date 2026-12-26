using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Variables, parameters, functions and types called like a built-in (len, copy, error, string), which hides it.
/// </summary>
[LydiusRule(
    "go/shadowed-builtin",
    FindingKind.Sast,
    "Name of a built-in used again",
    Severity.Low,
    "Variables, parameters, functions and types called like a built-in (len, copy, error, string), which hides it.",
    HelpUri = "https://go.dev/ref/spec#Predeclared_identifiers",
    Group = "Naming",
    IsCodeSmell = true)]
public sealed class ShadowedBuiltinRule() : GoNodeRule("short_var_declaration", "var_spec", "const_spec", "parameter_declaration", "variadic_parameter_declaration", "range_clause", "function_declaration", "type_spec", "type_alias")
{
    protected override GoRuleMatch? Check(GoNode node)
    {
        var names = node.Kind is "short_var_declaration" or "range_clause" ? G.Items(node.Field("left")) : [.. node.Fields("name")];
        return names.Find(n => n.Kind is "identifier" or "type_identifier" && BuiltIns.Contains(n.Text)) is { } name && !(node.Kind == "range_clause" && !node.Children.Any(c => c.Kind == ":=")) ? At(name, $"{name.Text} is a name of Go itself, which this hides. Choose another.") : null;
    }

    /// <summary>Not those that newer versions of Go added (<c>min</c>, <c>max</c>, <c>clear</c>, <c>any</c>), which older code uses freely.</summary>
    private static readonly HashSet<string> BuiltIns = new(StringComparer.Ordinal)
    {
        "append", "cap", "close", "complex", "copy", "delete", "imag", "len", "make", "new", "panic", "print", "println", "real", "recover",
        "bool", "byte", "error", "float32", "float64", "int", "int8", "int16", "int32", "int64", "rune", "string", "uint", "uint8", "uint16", "uint32", "uint64", "uintptr",
        "true", "false", "nil", "iota",
    };
}
