using System.Text.RegularExpressions;
using Lydius.Analyzers.Go.Syntax;

namespace Lydius.Rules.Go;

/// <summary>
/// Whether a string is built at run time from a value that is not a constant (<c>+</c>, <c>+=</c>, <c>fmt.Sprintf</c>,
/// <c>strings.Join</c>, <c>strings.Builder</c>), followed through the variables of the function. Numbers do not count: they
/// cannot carry SQL or shell syntax.
/// </summary>
internal static partial class Strings
{
    private const int MaxDepth = 6;

    /// <summary>How the string is built ("concatenation", "fmt.Sprintf"…), or null when it is a constant or unknown.</summary>
    public static string? HowBuilt(GoNode? expression) => expression is null ? null : HowBuilt(expression, 0);

    /// <summary>Whether the value is a constant or a number, or built only from those.</summary>
    public static bool IsConstant(GoNode? expression) => expression is not null && IsConstant(expression, 0);

    /// <summary>The constant parts of a string expression, in order, through variables.</summary>
    public static string Fragments(GoNode? expression)
    {
        var text = new List<string>();
        Fragments(expression, 0, text);
        return string.Concat(text);
    }

    private static bool IsConstant(GoNode expression, int depth)
    {
        expression = G.Unwrap(expression);
        if (G.IsLiteral(expression))
        {
            return true;
        }

        if (depth > MaxDepth)
        {
            return false;
        }

        return expression.Kind switch
        {
            "binary_expression" => IsConstant(expression.Field("left")!, depth + 1) && IsConstant(expression.Field("right")!, depth + 1),
            "identifier" => IsConstantName(expression, depth),
            // Constants of other packages (schema.TableUsers): exported and never a local variable's field.
            "selector_expression" => expression.Tree.Resolve(expression) is not null,
            "call_expression" => IsNumeric(expression) || (G.Calls(expression, "fmt.Sprintf", "fmt.Sprint", "strings.Join", "strings.Repeat", "strings.TrimSpace", "strings.TrimSuffix", "strings.TrimRight", "strings.TrimPrefix")
                && G.Args(expression).All(a => IsConstant(a, depth + 1))),
            "composite_literal" => (expression.Field("body")?.NamedChildren ?? []).All(e => e.Kind == "literal_element" && e.NamedChildren.FirstOrDefault() is { } value && IsConstant(value, depth + 1)),
            _ => false,
        };
    }

    private static bool IsConstantName(GoNode name, int depth)
    {
        var variables = G.VariablesOf(name);
        if (variables.Count == 0)
        {
            return false;
        }

        return variables.TrueForAll(v => IsNumber(v.Type)
            || (v.Value is { } value && v.Statement.Kind != "range_clause" && IsConstant(value, depth + 1))
            || (v.Value is null && v.Statement.Kind == "var_spec"));
    }

    private static bool IsNumber(GoNode? type) => type?.Text is "int" or "int8" or "int16" or "int32" or "int64" or "uint" or "uint8" or "uint16" or "uint32" or "uint64" or "float32" or "float64" or "bool";

    private static bool IsNumeric(GoNode call) => G.Calls(call, "strconv.Itoa", "strconv.FormatInt", "strconv.FormatUint", "strconv.FormatBool", "strconv.FormatFloat")
        || G.Name(call) is "len" or "cap" or "int" or "int64" or "int32" or "uint" or "uint64" && G.Receiver(call) is null;

    private static string? HowBuilt(GoNode expression, int depth)
    {
        expression = G.Unwrap(expression);
        if (depth > MaxDepth)
        {
            return null;
        }

        return expression.Kind switch
        {
            "binary_expression" when G.Op(expression) == "+" => IsConstant(expression) ? null : HowBuilt(expression.Field("left")!, depth + 1) ?? HowBuilt(expression.Field("right")!, depth + 1) ?? "concatenation",
            "identifier" => HowAssigned(expression, depth),
            "call_expression" => HowCalled(expression, depth),
            _ => null,
        };
    }

    private static string? HowAssigned(GoNode name, int depth)
    {
        foreach (var variable in G.VariablesOf(name))
        {
            if (variable.Value is not { } value || variable.Statement.Kind == "range_clause" || variable.Name.StartIndex > name.StartIndex)
            {
                continue;
            }

            if (variable.Statement.Kind == "assignment_statement" && G.Op(variable.Statement) == "+=" && !IsConstant(value))
            {
                return "concatenation";
            }

            if (HowBuilt(value, depth + 1) is { } how)
            {
                return how;
            }
        }

        return null;
    }

    private static string? HowCalled(GoNode call, int depth)
    {
        if (G.Calls(call, "fmt.Sprintf") && G.Args(call) is [{ } format, ..] arguments)
        {
            return FormatsText(format, [.. arguments.Skip(1)]) ? "fmt.Sprintf" : null;
        }

        if (G.Calls(call, "fmt.Sprint", "fmt.Sprintln"))
        {
            return G.Args(call).All(IsConstant) ? null : "fmt.Sprint";
        }

        if (G.Calls(call, "strings.Join"))
        {
            return Joined(call);
        }

        if (G.Calls(call, "strings.TrimSpace", "strings.TrimSuffix", "strings.TrimRight", "strings.TrimPrefix", "strings.ReplaceAll", "strings.Replace"))
        {
            return G.Arg(call, 0) is { } text ? HowBuilt(text, depth + 1) : null;
        }

        return null;
    }

    /// <summary><c>strings.Join([]string{"a", b}, " ")</c> with a value that is not a constant in the literal.</summary>
    private static string? Joined(GoNode call) => G.Arg(call, 0) is { Kind: "composite_literal" } list && !IsConstant(list) ? "strings.Join" : null;

    /// <summary>Whether a value that is not a constant goes where the format writes text (<c>%s</c>, <c>%v</c>), not a number (<c>%d</c>).</summary>
    private static bool FormatsText(GoNode format, List<GoNode> values)
    {
        if (G.Text(format) is not { } text)
        {
            return !IsConstant(format) && HowBuilt(format, 1) is not null || values.Exists(v => !IsConstant(v));
        }

        var verbs = Verb().Matches(text).Select(m => m.Groups[1].Value).Where(v => v != "%").ToList();
        return values.Where((value, i) => !IsConstant(value) && (i >= verbs.Count || verbs[i] is not ("d" or "f" or "t" or "x" or "X" or "c" or "e" or "g" or "b" or "o" or "T"))).Any();
    }

    private static void Fragments(GoNode? expression, int depth, List<string> text)
    {
        if (expression is null || depth > MaxDepth)
        {
            return;
        }

        expression = G.Unwrap(expression);
        switch (expression.Kind)
        {
            case "interpreted_string_literal" or "raw_string_literal":
                text.Add(GoSyntaxTree.StringValue(expression) ?? string.Empty);
                break;

            case "binary_expression":
                Fragments(expression.Field("left"), depth + 1, text);
                Fragments(expression.Field("right"), depth + 1, text);
                break;

            case "identifier":
                foreach (var value in G.VariablesOf(expression).Where(v => v.Name.StartIndex <= expression.StartIndex).Select(v => v.Value))
                {
                    Fragments(value, depth + 1, text);
                }

                break;

            case "call_expression" when G.Called(expression) is { } called && (called.StartsWith("fmt.Sprint", StringComparison.Ordinal) || called.StartsWith("strings.", StringComparison.Ordinal)):
                foreach (var argument in G.Args(expression))
                {
                    Fragments(argument, depth + 1, text);
                }

                break;

            case "composite_literal":
                foreach (var element in (expression.Field("body")?.NamedChildren ?? []).Where(e => e.Kind == "literal_element"))
                {
                    Fragments(element.NamedChildren.FirstOrDefault(), depth + 1, text);
                }

                break;
        }
    }

    [GeneratedRegex(@"%[-+# 0]*(?:\[\d+\])?(?:\d+|\*)?(?:\.(?:\d+|\*)?)?([a-zA-Z%])", RegexOptions.CultureInvariant)]
    private static partial Regex Verb();
}
