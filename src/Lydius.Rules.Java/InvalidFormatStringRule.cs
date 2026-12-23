using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>String.format</c> and <c>printf</c> with fewer arguments than the text asks for, or with an unknown conversion:
/// they throw.
/// </summary>
[LydiusRule(
    "java/invalid-format-string",
    FindingKind.Sast,
    "Format text that does not match its arguments",
    Severity.High,
    "String.format and printf with fewer arguments than the text asks for, or with an unknown conversion: they throw.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2275",
    Group = "Reliability")]
public sealed class InvalidFormatStringRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        var args = J.Args(node);
        if (!Formats(node))
        {
            return null;
        }

        var isFormatted = J.Name(node) == "formatted";
        var format = isFormatted ? J.Receiver(node) : args.FirstOrDefault(a => J.Text(a) is not null);
        if (format is null || J.Text(format) is not { } text || !isFormatted && !args[0].Equals(format) && !(args.Count > 1 && args[1].Equals(format)))
        {
            return null;
        }

        var values = isFormatted ? args : [.. args.SkipWhile(a => !a.Equals(format)).Skip(1)];
        if (values is [{ } single] && CanBeArray(single))
        {
            return null;
        }

        if (FormatText.Needed(text) is not { } needed)
        {
            return At(format, "This text has a conversion that does not exist, so the call throws.");
        }

        return needed > values.Count ? At(node, $"The text asks for {needed} values and gets {values.Count}, so the call throws.") : null;
    }

    private static bool Formats(JavaNode node) => J.IsStaticCall(node, "java.lang.String", "format")
        || J.Name(node) is "printf" && J.Receiver(node)?.Text is "System.out" or "System.err"
        || J.Name(node) == "formatted" && J.Receiver(node)?.Kind == "string_literal";

    private static bool CanBeArray(JavaNode value) => J.IsArray(value) || value.Kind is "array_creation_expression" || value.Kind == "identifier" && J.TypeOf(value) is null;
}
