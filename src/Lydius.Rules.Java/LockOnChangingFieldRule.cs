using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>synchronized</c> on a field that is not <c>final</c>: after an assignment, two threads hold different locks.
/// </summary>
[LydiusRule(
    "java/lock-on-changing-field",
    FindingKind.Sast,
    "Lock on a field that can change",
    Severity.High,
    "synchronized on a field that is not final: after an assignment, two threads hold different locks.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2445",
    Group = "Reliability")]
public sealed class LockOnChangingFieldRule() : JavaNodeRule("synchronized_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.FirstOrDefault(c => c.Kind == "parenthesized_expression") is { } holder && J.Inner(holder) is { } locked && (J.VariableOf(locked) is { IsField: true } field && !J.Has(field.Declaration, "final") && field.Declaration.Kind == "field_declaration" || locked.Kind == "object_creation_expression") ? At(locked, "Two threads can hold different locks here. Make the field private and final.") : null;
}
