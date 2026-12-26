using Lydius.Analyzers.Go.Syntax;

namespace Lydius.Rules.Go;

/// <summary>Byte slices given to cryptography: salts, IVs and nonces.</summary>
internal static class Bytes
{
    /// <summary>Whether they are written in the code: <c>[]byte("…")</c>, <c>[]byte{1, 2}</c>, or a variable that only ever is one.</summary>
    public static bool IsConstant(GoNode? value)
    {
        if (value is null)
        {
            return false;
        }

        value = G.Unwrap(value);
        return value.Kind switch
        {
            "interpreted_string_literal" or "raw_string_literal" or "nil" => true,
            "composite_literal" => (value.Field("body")?.NamedChildren ?? []).All(e => e.NamedChildren.FirstOrDefault() is { } item && G.IsLiteral(item)) && !IsWritten(value),
            "identifier" => G.Constant(value) is { } constant && !IsFilled(value) && IsConstant(constant),
            _ => false,
        };
    }

    /// <summary>Whether they are <c>make([]byte, n)</c>, all zeros, and nothing fills them before they are used.</summary>
    public static bool IsNeverFilled(GoNode? value)
    {
        if (value is null)
        {
            return false;
        }

        value = G.Unwrap(value);
        return value.Kind == "identifier" ? G.Constant(value) is { Kind: "call_expression" } made && G.Name(made) == "make" && !IsFilled(value) : G.Name(value) == "make" && G.Receiver(value) is null;
    }

    /// <summary>An array literal that a variable gets and something fills later is not constant.</summary>
    private static bool IsWritten(GoNode literal) => literal.Ancestors().FirstOrDefault(a => a.Kind is "short_var_declaration" or "var_spec") is { } declaration
        && (declaration.Kind == "var_spec" ? declaration.Field("name") : G.Items(declaration.Field("left")).FirstOrDefault()) is { } name && IsFilled(name);

    /// <summary>Whether the variable is also given to another call (<c>rand.Read(iv)</c>, <c>copy(iv, x)</c>), sliced or indexed in an assignment.</summary>
    private static bool IsFilled(GoNode name) => G.Declaration(name) is { } function && G.Uses(function, name).Any(use =>
        use.Ancestors().TakeWhile(a => a.Kind is "argument_list" or "slice_expression" or "index_expression" or "unary_expression" or "expression_list" or "call_expression").ToList() is { } around
        && (around.Exists(a => a.Kind == "call_expression" && !IsReader(a)) || around.Exists(a => a.Parent is { Kind: "assignment_statement" } assignment && a.Equals(assignment.Field("left")))));

    /// <summary>Calls that use the bytes and do not change them.</summary>
    private static bool IsReader(GoNode call) => G.Name(call) is "len" or "append" or "Seal" or "Open" or "string" || G.Called(call) is { } called
        && (called.StartsWith("crypto/cipher.New", StringComparison.Ordinal) || called.EndsWith(".Key", StringComparison.Ordinal) || called.EndsWith(".IDKey", StringComparison.Ordinal) || called.StartsWith("encoding/", StringComparison.Ordinal) || called.StartsWith("fmt.", StringComparison.Ordinal));
}
