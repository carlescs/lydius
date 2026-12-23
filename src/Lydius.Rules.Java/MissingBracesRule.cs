using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>if</c>, <c>else</c> and loops whose body is a single statement without <c>{}</c>.
/// </summary>
[LydiusRule(
    "java/missing-braces",
    FindingKind.Sast,
    "Statement without braces",
    Severity.Low,
    "if, else and loops whose body is a single statement without {}.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-121",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class MissingBracesRule() : JavaNodeRule("if_statement", "for_statement", "enhanced_for_statement", "while_statement", "do_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if ((node.Kind == "if_statement" ? new[] { node.Field("consequence"), node.Field("alternative") } : [node.Field("body")]).FirstOrDefault(b => b is not null && b.Kind is not ("block" or "if_statement" or ";")) is { } body)
        {
            return At(body, "Braces keep a second line from running always.");
        }

        return null;
    }
}
