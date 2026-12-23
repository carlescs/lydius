using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>static public</c>, <c>final static</c>.
/// </summary>
[LydiusRule(
    "java/modifier-order",
    FindingKind.Sast,
    "Modifiers in an unusual order",
    Severity.Info,
    "static public, final static.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1124",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ModifierOrderRule() : JavaNodeRule("modifiers")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Children.Select(c => Array.IndexOf(Order, c.Kind)).Where(i => i >= 0).ToList() is { Count: > 1 } positions && !positions.SequenceEqual(positions.Order()) ? At(node, "The usual order is public abstract static final transient volatile synchronized.") : null;

    private static readonly string[] Order = ["public", "protected", "private", "abstract", "default", "static", "final", "transient", "volatile", "synchronized", "native", "strictfp"];
}
