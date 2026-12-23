using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Private fields that are read but that nothing ever sets: they always hold the default value.
/// </summary>
[LydiusRule(
    "csharp/unassigned-field",
    FindingKind.Sast,
    "Private field that is never assigned",
    Severity.Low,
    "Private fields that are read but that nothing ever sets: they always hold the default value.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3459",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class UnassignedFieldRule : CSharpNodeRule<FieldDeclarationSyntax>
{
    protected override RuleMatch? Check(FieldDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (!Facts.IsPrivate(node) || node.Parent is not TypeDeclarationSyntax type || Facts.IsPartial(type) || node.AttributeLists.Count > 0 || node.Declaration.Variables is not [{ Initializer: null } variable] || type.AttributeLists.Count > 0
            || model.GetTypeInfo(node.Declaration.Type, ct).Type is not { TypeKind: not TypeKind.Error } fieldType || fieldType is { IsValueType: true, SpecialType: SpecialType.None, TypeKind: not TypeKind.Enum })
        {
            return null;
        }

        var name = variable.Identifier.ValueText;
        var uses = type.DescendantNodes().OfType<IdentifierNameSyntax>().Where(i => i.Identifier.ValueText == name).ToList();
        return uses.Count > 0 && !uses.Any(u => Facts.IsWritten(u) || u.Parent is MemberAccessExpressionSyntax access && access.Name == u && Facts.IsWritten(access) || u.Parent is NameColonSyntax or ArgumentSyntax { RefKindKeyword.RawKind: not 0 } || u.Ancestors().Any(a => a is TupleExpressionSyntax))
            && uses.Any(u => model.GetSymbolInfo(u, ct).Symbol is IFieldSymbol)
            ? At(node, variable.Identifier, $"Nothing sets {name}, so it always holds the default value. Assign it, or remove it.")
            : null;
    }
}
