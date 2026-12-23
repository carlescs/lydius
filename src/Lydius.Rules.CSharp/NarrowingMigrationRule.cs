using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>AlterColumn</c> with a smaller <c>maxLength</c> than <c>oldMaxLength</c>, or a narrower number type: the
/// migration fails, or cuts data that is there.
/// </summary>
[LydiusRule(
    "csharp/narrowing-migration",
    FindingKind.Sast,
    "Migration that makes a column smaller",
    Severity.Medium,
    "AlterColumn with a smaller maxLength than oldMaxLength, or a narrower number type: the migration fails, or cuts data that is there.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-8747",
    Group = "Entity Framework")]
public sealed class NarrowingMigrationRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (Facts.CalledName(node) != "AlterColumn" || node.FirstAncestorOrSelf<MethodDeclarationSyntax>()?.Identifier.ValueText != "Up")
        {
            return null;
        }

        long? Number(string name) => node.ArgumentList.Arguments.FirstOrDefault(a => a.NameColon?.Name.Identifier.ValueText == name) is { } argument ? Expressions.IntegerConstant(argument.Expression, model, ct) : null;
        var type = (node.Expression as MemberAccessExpressionSyntax)?.Name is GenericNameSyntax generic ? generic.TypeArgumentList.Arguments[0].ToString() : null;
        var old = node.ArgumentList.Arguments.FirstOrDefault(a => a.NameColon?.Name.Identifier.ValueText == "oldClrType")?.Expression is TypeOfExpressionSyntax written ? written.Type.ToString() : null;
        return Number("maxLength") is { } length && Number("oldMaxLength") is { } before && length < before || type is not null && old is not null && Array.IndexOf(Numbers, type) is >= 0 and var now && now < Array.IndexOf(Numbers, old)
            ? At(node, "This fails, or cuts data that is there. Convert the data first, in a migration of its own.") : null;
    }

    private static readonly string[] Numbers = ["byte", "short", "int", "long"];
}
