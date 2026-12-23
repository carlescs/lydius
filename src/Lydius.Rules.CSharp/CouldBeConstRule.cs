using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Private <c>static readonly</c> fields of numbers, strings and bools whose value the compiler knows.
/// </summary>
[LydiusRule(
    "csharp/could-be-const",
    FindingKind.Sast,
    "Constant not marked const",
    Severity.Info,
    "Private static readonly fields of numbers, strings and bools whose value the compiler knows.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3353",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class CouldBeConstRule : CSharpNodeRule<FieldDeclarationSyntax>
{
    protected override RuleMatch? Check(FieldDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.IsPrivate(node) && node.Has(SyntaxKind.StaticKeyword) && node.Has(SyntaxKind.ReadOnlyKeyword) && node.Declaration.Variables is [{ Initializer.Value: { } value } variable]
            && model.GetConstantValue(value, ct) is { HasValue: true, Value: not null } && model.GetTypeInfo(node.Declaration.Type, ct).Type?.SpecialType is not (null or SpecialType.None or SpecialType.System_Object)
            ? At(node, variable.Identifier, $"{variable.Identifier.ValueText} is known when compiling. Make it const.")
            : null;
}
