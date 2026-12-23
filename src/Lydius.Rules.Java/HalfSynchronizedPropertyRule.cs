using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// A <c>synchronized</c> setter whose getter is not (and is not <c>volatile</c>): readers may see an old value.
/// </summary>
[LydiusRule(
    "java/half-synchronized-property",
    FindingKind.Sast,
    "Only the setter or getter is synchronized",
    Severity.Medium,
    "A synchronized setter whose getter is not (and is not volatile): readers may see an old value.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2886",
    Group = "Reliability")]
public sealed class HalfSynchronizedPropertyRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Has(node, "synchronized") && node.Field("name") is { } name && name.Text.Length > 3 && name.Text[..3] is ("get" or "set") and var prefix && J.Parameters(node).Count == (prefix == "set" ? 1 : 0) && J.MethodNamed(J.Owner(node), (prefix == "get" ? "set" : "get") + name.Text[3..], prefix == "get" ? 1 : 0) is { } other && !J.Has(other, "synchronized") && !J.Has(other, "abstract") && !other.Descendants("synchronized_statement").Any()
            && !J.Variables(node.Tree)[char.ToLowerInvariant(name.Text[3]) + name.Text[4..]].Any(v => v.IsField && J.Has(v.Declaration, "volatile")))
        {
            return At(other.Field("name")!, $"{name.Text} is synchronized and this is not, so threads may see an old value.");
        }

        return null;
    }
}
