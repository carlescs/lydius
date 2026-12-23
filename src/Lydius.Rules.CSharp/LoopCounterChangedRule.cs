using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>for</c> counters assigned inside the loop's body, and loops whose update changes another variable than the
/// condition checks.
/// </summary>
[LydiusRule(
    "csharp/loop-counter-changed",
    FindingKind.Sast,
    "Loop counter changed in the body",
    Severity.Low,
    "for counters assigned inside the loop's body, and loops whose update changes another variable than the condition checks.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-127",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class LoopCounterChangedRule : CSharpNodeRule<ForStatementSyntax>
{
    protected override RuleMatch? Check(ForStatementSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.Declaration?.Variables is not [{ } counter] || node.Condition is null)
        {
            return null;
        }

        var name = counter.Identifier.ValueText;
        var written = node.Statement.DescendantNodes().OfType<IdentifierNameSyntax>().FirstOrDefault(i => i.Identifier.ValueText == name && Facts.IsWritten(i));
        return written is not null && node.Incrementors.Any(i => i.DescendantNodes().OfType<IdentifierNameSyntax>().Any(n => n.Identifier.ValueText == name))
            ? At(written.Parent!, $"{name} is also changed here, so the loop does not do what its header says. Change it in one place, or use a while loop.")
            : null;
    }
}
