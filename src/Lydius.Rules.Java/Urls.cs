using Lydius.Analyzers.Java.Syntax;

namespace Lydius.Rules.Java;

/// <summary>What the start of a URL built at run time tells about where it points.</summary>
internal static class Urls
{
    private const int MaxDepth = 5;

    /// <summary>
    /// The constant text a string starts with: <c>https://api.example.com/users/</c> for
    /// <c>"https://api.example.com/users/" + id</c> or <c>String.format("https://api.example.com/users/%s", id)</c>;
    /// null when it starts with a value.
    /// </summary>
    public static string? ConstantPrefix(JavaNode expression) => ConstantPrefix(expression, 0);

    private static string? ConstantPrefix(JavaNode expression, int depth)
    {
        expression = JavaSyntaxTree.Unwrap(expression);
        if (depth > MaxDepth)
        {
            return null;
        }

        return expression.Kind switch
        {
            "string_literal" => JavaSyntaxTree.StringValue(expression),
            "binary_expression" when expression.Field("left") is { } left => ConstantPrefix(left, depth + 1),
            "identifier" when Code.Values(expression).ToList() is [var only] => ConstantPrefix(only, depth + 1),
            "object_creation_expression" when JavaSyntaxTree.Arguments(expression) is [var only] => ConstantPrefix(only, depth + 1),
            "method_invocation" => CallPrefix(expression, depth),
            _ => null,
        };
    }

    private static string? CallPrefix(JavaNode call, int depth)
    {
        var arguments = JavaSyntaxTree.Arguments(call);
        var receiver = JavaSyntaxTree.Receiver(call);
        return JavaSyntaxTree.MethodName(call) switch
        {
            "format" when receiver is { Text: "String" } && arguments.Count > 0 => BeforeFormat(ConstantPrefix(arguments[0], depth + 1)),
            "formatted" when receiver is not null => BeforeFormat(ConstantPrefix(receiver, depth + 1)),
            "create" or "fromHttpUrl" or "fromUriString" when arguments.Count == 1 => ConstantPrefix(arguments[0], depth + 1),
            _ => null,
        };
    }

    private static string? BeforeFormat(string? format) =>
        format?.IndexOf('%', StringComparison.Ordinal) is int at and >= 0 ? format[..at] : format;

    /// <summary>
    /// Whether a prefix fixes the target: a path with more than its leading slash (<c>"/" + next</c> can become
    /// <c>//evil.example</c>), or a scheme and host followed by a slash.
    /// </summary>
    public static bool FixesTarget(string? prefix)
    {
        if (prefix is null)
        {
            return false;
        }

        if (prefix.Length >= 2 && prefix[0] == '/' && prefix[1] is not ('/' or '\\'))
        {
            return true;
        }

        foreach (var scheme in (ReadOnlySpan<string>)["https://", "http://"])
        {
            if (prefix.StartsWith(scheme, StringComparison.OrdinalIgnoreCase))
            {
                return prefix[scheme.Length..].IndexOf('/', StringComparison.Ordinal) > 0;
            }
        }

        return false;
    }

    /// <summary>
    /// A check before <paramref name="sink"/> in its method: a call testing the URL's variable (<c>startsWith</c>, an
    /// allowlist's <c>contains</c>, <c>matches</c>, <c>isAllowed…</c>), or a read of any URL's host.
    /// </summary>
    public static bool IsChecked(JavaNode sink, JavaNode url)
    {
        if (Code.EnclosingMethod(sink) is not { } method)
        {
            return false;
        }

        var variable = JavaSyntaxTree.Unwrap(url) is { Kind: "identifier" } id ? id.Text : null;
        return method.Descendants("method_invocation").Any(call => call.StartLine <= sink.StartLine && !call.Equals(sink)
            && (JavaSyntaxTree.MethodName(call) is "getHost" or "getAuthority"
                || IsCheckName(JavaSyntaxTree.MethodName(call)) && (variable is null || call.Text.Contains(variable, StringComparison.Ordinal))));
    }

    private static bool IsCheckName(string? name) =>
        name is "startsWith" or "equals" or "equalsIgnoreCase" or "contains" or "matches"
        || name is not null && (name.StartsWith("isAllowed", StringComparison.Ordinal) || name.StartsWith("isSafe", StringComparison.Ordinal)
            || name.StartsWith("isTrusted", StringComparison.Ordinal) || name.StartsWith("validate", StringComparison.Ordinal));
}
