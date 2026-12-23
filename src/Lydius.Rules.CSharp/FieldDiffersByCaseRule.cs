using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>protected int Count</c> in the base class and <c>count</c> in this one: easy to pick the wrong one.
/// </summary>
[LydiusRule(
    "csharp/field-differs-by-case",
    FindingKind.Sast,
    "Field that differs from the base class only by case",
    Severity.Medium,
    "protected int Count in the base class and count in this one: easy to pick the wrong one.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4025",
    Group = "Naming",
    IsCodeSmell = true)]
public sealed class FieldDiffersByCaseRule : CSharpNodeRule<FieldDeclarationSyntax>
{
    protected override RuleMatch? Check(FieldDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        foreach (var variable in node.Declaration.Variables)
        {
            for (var parent = (model.GetDeclaredSymbol(variable, ct) as IFieldSymbol)?.ContainingType.BaseType; parent is { SpecialType: SpecialType.None }; parent = parent.BaseType)
            {
                if (parent.GetMembers().OfType<IFieldSymbol>().FirstOrDefault(f => !f.IsImplicitlyDeclared && f.DeclaredAccessibility != Accessibility.Private && f.Name.Equals(variable.Identifier.ValueText, StringComparison.OrdinalIgnoreCase)) is { } other)
                {
                    return At(node, variable.Identifier, $"{parent.Name} has {other.Name}: easy to pick the wrong one. Give it another name.");
                }
            }
        }

        return null;
    }
}
