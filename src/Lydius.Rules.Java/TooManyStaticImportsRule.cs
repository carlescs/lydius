using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// More static imports than the maximum: readers cannot tell where a name comes from.
/// </summary>
[LydiusRule(
    "java/too-many-static-imports",
    FindingKind.Sast,
    "Too many static imports",
    Severity.Info,
    "More static imports than the maximum: readers cannot tell where a name comes from.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3030",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum static imports", "The highest number of static imports a file may have without being reported.", Default = DefaultMaximum, Minimum = 0, Maximum = 100)]
public sealed class TooManyStaticImportsRule(RuleParameters? parameters = null) : JavaNodeRule("program")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 4;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.Where(c => c.Kind == "import_declaration" && c.Children.Any(k => k.Kind == "static")).ToList() is var imports && imports.Count > maximum && !J.HasTests(node.Tree) ? At(imports[0], $"This file has {imports.Count} static imports, above the maximum of {maximum}. Write the class in front.") : null;
}
