using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>builder.append("a" + b)</c>: it makes a text only to copy it.
/// </summary>
[LydiusRule(
    "java/concatenation-in-append",
    FindingKind.Sast,
    "Concatenation inside append",
    Severity.Info,
    "builder.append(\"a\" + b): it makes a text only to copy it.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3024",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class ConcatenationInAppendRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Name(node) == "append" && J.Args(node) is [{ Kind: "binary_expression" } sum] && J.Op(sum) == "+" && J.IsBuilder(J.Chain(node).Last() is { } first ? J.Receiver(first) : null) && J.IsString(sum) && !Strings.IsConstant(sum))
        {
            return At(sum, "Call append for each part.");
        }

        return null;
    }
}
