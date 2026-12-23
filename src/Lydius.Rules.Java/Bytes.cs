using Lydius.Analyzers.Java.Syntax;

namespace Lydius.Rules.Java;

/// <summary>Bytes that are written in the source: keys, salts, seeds and initialization vectors that should not be.</summary>
internal static class Bytes
{
    /// <summary>
    /// Whether an expression always has the same value: a literal, an array of literals, a text's <c>getBytes()</c>, or a
    /// variable that starts with one and that nothing changes or passes on.
    /// </summary>
    public static bool IsConstant(JavaNode expression)
    {
        expression = J.Inner(expression);
        if (J.IsLiteral(expression))
        {
            return true;
        }

        if (expression.Kind == "method_invocation")
        {
            return J.Name(expression) == "getBytes" && J.Receiver(expression) is { } text && IsConstant(text);
        }

        if (expression.Kind == "array_creation_expression")
        {
            return expression.Field("value") is not { } initializer || initializer.NamedChildren.All(c => IsConstant(c));
        }

        if (expression.Kind == "array_initializer")
        {
            return expression.NamedChildren.All(c => IsConstant(c));
        }

        return expression.Kind == "cast_expression" && expression.Field("value") is { } value ? IsConstant(value)
            : J.VariableOf(expression) is { Value: { } start, IsParameter: false } variable && !start.Equals(expression) && IsConstant(start) && !IsPassedOn(variable, expression);
    }

    /// <summary>Whether the file uses the variable in another way than as this value: a call may fill the array.</summary>
    private static bool IsPassedOn(J.Variable variable, JavaNode use) => variable.Scope.Descendants("identifier")
        .Any(i => i.Text == variable.Name.Text && !i.Equals(variable.Name) && !i.Equals(use) && i.Parent?.Kind is "argument_list" or "assignment_expression" or "array_access");
}
