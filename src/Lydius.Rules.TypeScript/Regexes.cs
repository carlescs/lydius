using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;

namespace Lydius.Rules.TypeScript;

/// <summary>Regular expressions in a file: <c>/…/</c> literals and <c>RegExp('…')</c> with a constant pattern.</summary>
internal static class Regexes
{
    /// <summary>The pattern of the regex that <paramref name="node"/> creates; null when it creates none, or the pattern is built.</summary>
    public static string? Pattern(TsNode node)
    {
        if (node.Kind == "regex")
        {
            return node.Field("pattern")?.Text;
        }

        return Ts.Callee(node) == "RegExp" && Ts.Args(node) is [{ } pattern, ..] ? TsSyntaxTree.StringValue(pattern) : null;
    }

    public static string Flags(TsNode node)
    {
        if (node.Kind == "regex")
        {
            return node.Field("flags")?.Text ?? string.Empty;
        }

        return Ts.Args(node) is [_, { } flags, ..] ? TsSyntaxTree.StringValue(flags) ?? "u" : string.Empty;
    }

    /// <summary>The first problem of this kind in the pattern (in <c>v</c> mode, where classes nest, none).</summary>
    public static RegexProblem? Problem(TsNode node, RegexIssue issue) => Pattern(node) is { } pattern && !Flags(node).Contains('v', StringComparison.Ordinal)
        ? RegexLint.Check(pattern, emptyClasses: true).FirstOrDefault(p => p.Issue == issue)
        : null;

    /// <summary>The regex an expression stands for: itself, or the <c>const</c> with this name that holds one.</summary>
    public static TsNode? Of(TsNode? expression)
    {
        if (expression is { Kind: "identifier" })
        {
            return expression.Tree.Nodes("variable_declarator").Where(d => d.Field("name")?.Text == expression.Text).ToList() is [{ } only] && only.Parent?.Children.FirstOrDefault()?.Kind == "const" && only.Field("value") is { } value && Pattern(value) is not null ? value : null;
        }

        return expression is not null && Pattern(expression) is not null ? expression : null;
    }
}
