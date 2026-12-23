using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Analysis;

namespace Lydius.Rules.Java;

/// <summary>Constant regular expressions: <c>Pattern.compile("…")</c> and the <c>String</c> methods that take one.</summary>
internal static class Regexes
{
    /// <summary>The regex a call uses, when it is constant.</summary>
    public static string? Pattern(JavaNode call)
    {
        if (J.Arg(call, 0) is not { } first || J.Text(first) is not { } pattern)
        {
            return null;
        }

        if (J.IsStaticCall(call, "java.util.regex.Pattern", "compile", "matches"))
        {
            return !IsLiteral(call) ? pattern : null;
        }

        return J.Receiver(call) is { } receiver && (J.IsString(receiver) || J.TypeOf(receiver) is null) && (J.Name(call), J.Args(call).Count) is ("matches", 1) or ("replaceAll" or "replaceFirst", 2) or ("split", 1 or 2) && !J.IsStaticCall(call, "java.util.regex.Pattern", "quote")
                ? pattern : null;
    }

    /// <summary>The flags of <c>Pattern.compile</c> as written; empty when it has none.</summary>
    public static string Flags(JavaNode call) => J.Name(call) == "compile" ? J.Arg(call, 1)?.Text ?? string.Empty : string.Empty;

    /// <summary>The first problem of this kind in the pattern (with <c>COMMENTS</c>, where spaces mean nothing, none).</summary>
    public static RegexProblem? Problem(JavaNode call, RegexIssue issue) => Pattern(call) is { } pattern && !Flags(call).Contains("COMMENTS", StringComparison.Ordinal) && !pattern.StartsWith("(?x", StringComparison.Ordinal)
        ? RegexLint.Check(pattern).FirstOrDefault(p => p.Issue == issue)
        : null;

    private static bool IsLiteral(JavaNode call) => Flags(call).Contains("LITERAL", StringComparison.Ordinal);
}
