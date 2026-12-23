using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>Message templates given to <c>ILogger</c> extension methods (<c>LogInformation</c>, <c>LogError</c>…).</summary>
internal static class LogTemplates
{
    public static bool IsLogger(InvocationExpressionSyntax call, SemanticModel model, CancellationToken ct) =>
        Facts.CalledName(call) is "Log" or "LogTrace" or "LogDebug" or "LogInformation" or "LogWarning" or "LogError" or "LogCritical"
        && Facts.Receiver(call) is { } receiver
        && (Facts.TypeOf(receiver, model, ct)?.Name == "ILogger" || Expressions.NameOf(receiver)?.TrimStart('_').EndsWith("logger", StringComparison.OrdinalIgnoreCase) == true);

    /// <summary>The message argument of a logger call: the first that is a string.</summary>
    public static ExpressionSyntax? Argument(InvocationExpressionSyntax call, SemanticModel model, CancellationToken ct) =>
        IsLogger(call, model, ct)
            ? call.ArgumentList.Arguments.Select(a => a.Expression).FirstOrDefault(e => Facts.TypeOf(e, model, ct)?.SpecialType == SpecialType.System_String)
            : null;

    /// <summary>The template when it is a constant.</summary>
    public static (ExpressionSyntax Node, string Text)? Of(InvocationExpressionSyntax call, SemanticModel model, CancellationToken ct) =>
        Argument(call, model, ct) is { } argument && model.GetConstantValue(argument, ct) is { HasValue: true, Value: string text } ? (argument, text) : null;

    /// <summary>The names of the placeholders in order, or null when the template is malformed.</summary>
    public static List<string>? Placeholders(string template)
    {
        var names = new List<string>();
        for (var i = 0; i < template.Length; i++)
        {
            if (template[i] == '{')
            {
                if (i + 1 < template.Length && template[i + 1] == '{')
                {
                    i++;
                    continue;
                }

                var end = template.IndexOf('}', i);
                var name = end < 0 ? string.Empty : template[(i + 1)..end].Split(',', ':')[0].TrimStart('@', '$');
                if (name.Length == 0 || !name.All(c => char.IsLetterOrDigit(c) || c is '_' or '.'))
                {
                    return null;
                }

                names.Add(name);
                i = end;
            }
        }

        return names;
    }
}
