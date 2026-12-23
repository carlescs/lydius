using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Composite format strings that throw a <c>FormatException</c> at run time (CWE-628): a placeholder whose index has
/// no argument (<c>string.Format("{0} {1}", a)</c>), and malformed braces (<c>"{0"</c>, <c>"}"</c>, <c>"{x}"</c>). Checks
/// constant format strings passed to parameters marked <c>[StringSyntax("CompositeFormat")]</c> or named
/// <c>format</c> with format arguments after them: <c>string.Format</c>, <c>StringBuilder.AppendFormat</c>,
/// <c>Console.WriteLine</c>, <c>TextWriter.Write</c> and the like. Arguments passed as an existing array are not
/// counted.
/// </summary>
[LydiusRule(
    "csharp/invalid-format-string",
    FindingKind.Sast,
    "Invalid format string",
    Severity.Medium,
    "Constant composite format strings with malformed braces or placeholders that have no argument, which throw at run time.",
    HelpUri = "https://cwe.mitre.org/data/definitions/628.html",
    Group = "Reliability")]
public sealed class InvalidFormatStringRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (model.GetSymbolInfo(invocation, ct).Symbol is not IMethodSymbol method
                || FormatParameter(method) is not { } formatIndex
                || method.Parameters.Length <= formatIndex + 1
                || invocation.ArgumentList.Arguments.Any(a => a.NameColon is not null)
                || invocation.ArgumentList.Arguments.Count <= formatIndex
                || model.GetConstantValue(invocation.ArgumentList.Arguments[formatIndex].Expression, ct) is not { HasValue: true, Value: string format })
            {
                continue;
            }

            var argumentCount = ArgumentCount(invocation, method, formatIndex, model, ct);
            if (Check(format, argumentCount) is { } problem)
            {
                yield return new RuleMatch(
                    invocation.ArgumentList.Arguments[formatIndex],
                    $"This format string {problem}, so the call throws a FormatException at run time (CWE-628). Fix the placeholders or the arguments.");
            }
        }
    }

    private static int? FormatParameter(IMethodSymbol method)
    {
        for (var i = 0; i < method.Parameters.Length; i++)
        {
            var parameter = method.Parameters[i];
            if (parameter.Type.SpecialType != SpecialType.System_String)
            {
                continue;
            }

            var marked = parameter.GetAttributes().Any(a => a.AttributeClass?.Name == "StringSyntaxAttribute"
                && a.ConstructorArguments is [{ Value: "CompositeFormat" }, ..]);
            if (marked || parameter.Name == "format")
            {
                return i;
            }
        }

        return null;
    }

    /// <summary>How many format arguments follow, or null when they come as an array whose length is unknown.</summary>
    private static int? ArgumentCount(InvocationExpressionSyntax invocation, IMethodSymbol method, int formatIndex, SemanticModel model, CancellationToken ct)
    {
        var rest = invocation.ArgumentList.Arguments.Skip(formatIndex + 1).ToList();
        var last = method.Parameters[^1];
        if (last.IsParams && rest.Count == 1 && model.GetTypeInfo(rest[0].Expression, ct).Type is IArrayTypeSymbol)
        {
            return rest[0].Expression switch
            {
                ArrayCreationExpressionSyntax { Initializer: { } init } => init.Expressions.Count,
                ImplicitArrayCreationExpressionSyntax { Initializer: var init } => init.Expressions.Count,
                CollectionExpressionSyntax collection when collection.Elements.All(e => e is ExpressionElementSyntax) => collection.Elements.Count,
                _ => null,
            };
        }

        return last.Type.Name is "ReadOnlySpan" ? null : rest.Count;
    }

    /// <summary>What is wrong with the format, or null.</summary>
    private static string? Check(string format, int? argumentCount)
    {
        var i = 0;
        while (i < format.Length)
        {
            var next = i + 1;
            switch (format[i])
            {
                case '{' when i + 1 < format.Length && format[i + 1] == '{':
                case '}' when i + 1 < format.Length && format[i + 1] == '}':
                    next = i + 2;
                    break;

                case '}':
                    return "has a '}' that closes nothing (write '}}' for a brace)";

                case '{':
                    var close = format.IndexOf('}', i + 1);
                    if (close < 0)
                    {
                        return "has a '{' that is never closed (write '{{' for a brace)";
                    }

                    if (CheckItem(format[(i + 1)..close], argumentCount) is { } problem)
                    {
                        return problem;
                    }

                    next = close + 1;
                    break;
            }

            i = next;
        }

        return null;
    }

    /// <summary>What is wrong with one format item (the text between its braces), or null.</summary>
    private static string? CheckItem(string item, int? argumentCount)
    {
        var end = item.IndexOfAny([',', ':']);
        var indexText = (end < 0 ? item : item[..end]).Trim();
        if (!int.TryParse(indexText, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var index))
        {
            return $"has a placeholder '{{{item}}}' without an argument number";
        }

        if (index < argumentCount)
        {
            return null;
        }

        var follow = argumentCount == 1 ? "argument follows" : "arguments follow";
        return argumentCount is null ? null : $"uses '{{{index}}}' but only {argumentCount} {follow} it";
    }
}
