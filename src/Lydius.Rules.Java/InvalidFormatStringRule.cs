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
        if (!(J.IsStaticCall(node, "java.lang.String", "format") || J.Name(node) is "printf" && J.Receiver(node)?.Text is "System.out" or "System.err" || J.Name(node) == "formatted" && J.Receiver(node)?.Kind == "string_literal"))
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
        if (values is [{ } single] && (J.IsArray(single) || single.Kind is "array_creation_expression" || single.Kind == "identifier" && J.TypeOf(single) is null))
        {
            return null;
        }

        return FormatText.Needed(text) is not { } needed ? At(format, "This text has a conversion that does not exist, so the call throws.")
            : needed > values.Count ? At(node, $"The text asks for {needed} values and gets {values.Count}, so the call throws.") : null;
    }
}
