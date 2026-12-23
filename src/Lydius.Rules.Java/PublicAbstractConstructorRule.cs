using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Only subclasses can call it.
/// </summary>
[LydiusRule(
    "java/public-abstract-constructor",
    FindingKind.Sast,
    "Public constructor of an abstract class",
    Severity.Info,
    "Only subclasses can call it.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5993",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class PublicAbstractConstructorRule() : JavaNodeRule("constructor_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Has(node, "public") && J.Has(J.Owner(node)!, "abstract") ? At(node.Field("name")!, "Only subclasses can call it. Make it protected.") : null;
}
