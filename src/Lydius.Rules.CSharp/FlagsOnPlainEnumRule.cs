using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Members with values that are neither one bit nor a combination of the others.
/// </summary>
[LydiusRule(
    "csharp/flags-on-plain-enum",
    FindingKind.Sast,
    "[Flags] on an enum that has no flags",
    Severity.Low,
    "Members with values that are neither one bit nor a combination of the others.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4070",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class FlagsOnPlainEnumRule : CSharpNodeRule<EnumDeclarationSyntax>
{
    protected override RuleMatch? Check(EnumDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (!Facts.HasAttribute(node.AttributeLists, "Flags") || node.Members.Any(m => m.EqualsValue is null))
        {
            return null;
        }

        var values = node.Members.Select(m => Expressions.IntegerConstant(m.EqualsValue!.Value, model, ct)).ToList();
        if (values.Exists(v => v is null))
        {
            return null;
        }

        var bits = values.Where(v => v is > 0 && (v & (v - 1)) == 0).Aggregate(0L, (all, v) => all | v!.Value);
        return values.Exists(v => v > 0 && (v & ~bits) != 0) ? At(node, node.Identifier, "Its values are no bits and no combinations of them. Remove [Flags], or number them 1, 2, 4….") : null;
    }
}
