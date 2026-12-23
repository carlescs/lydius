using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Classes with more parents, counted within the file, than the maximum.
/// </summary>
[LydiusRule(
    "java/deep-inheritance",
    FindingKind.Sast,
    "Deep inheritance in a file",
    Severity.Low,
    "Classes with more parents, counted within the file, than the maximum.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-110",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum depth", "The highest number of parent classes in the same file that is not reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 50)]
public sealed class DeepInheritanceRule(RuleParameters? parameters = null) : JavaNodeRule("class_declaration")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 5;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override JavaRuleMatch? Check(JavaNode node)
    {
        var depth = 0;
        var current = node;
        while (depth <= maximum && J.Simple(J.Superclass(current)) is { Length: > 0 } parent && node.Tree.Nodes("class_declaration").FirstOrDefault(c => c.Field("name")?.Text == parent && !c.Equals(current)) is { } next)
        {
            depth++;
            current = next;
        }

        return depth > maximum ? At(node.Field("name")!, $"This class has more than {maximum} parents. Use a field instead of a parent.") : null;
    }
}
