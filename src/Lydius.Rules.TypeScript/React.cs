using Lydius.Analyzers.TypeScript.Syntax;

namespace Lydius.Rules.TypeScript;

/// <summary>What React components look like in syntax.</summary>
internal static class React
{
    /// <summary>The state variable that <paramref name="setter"/> sets, when the function has <c>const [value, setter] = useState(…)</c>.</summary>
    public static string? StateOf(TsNode function, string setter)
    {
        foreach (var declarator in Ts.Own(function).Where(n => n.Kind == "variable_declarator"))
        {
            if (declarator.Field("name") is { Kind: "array_pattern" } pattern && declarator.Field("value") is { Kind: "call_expression" } call && Ts.Callee(call) is "useState" or "React.useState"
                && pattern.NamedChildren.Where(c => c.Kind == "identifier").ToList() is [var value, var set] && set.Text == setter)
            {
                return value.Text;
            }
        }

        return null;
    }
}
