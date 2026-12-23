using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>array.toString()</c> gives something like <c>[I@1b6d3586</c>, and <c>equals</c> compares the references.
/// </summary>
[LydiusRule(
    "java/array-tostring",
    FindingKind.Sast,
    "toString, hashCode or equals of an array",
    Severity.Medium,
    "array.toString() gives something like [I@1b6d3586, and equals compares the references.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2116",
    Group = "Reliability")]
public sealed class ArrayTostringRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Name(node) is ("toString" or "hashCode" or "equals") and var name && J.Receiver(node) is { } receiver && J.IsArray(receiver) && J.Args(node).Count == (name == "equals" ? 1 : 0))
        {
            return At(node, $"This says nothing about the elements. Use Arrays.{name}.");
        }

        return null;
    }
}
