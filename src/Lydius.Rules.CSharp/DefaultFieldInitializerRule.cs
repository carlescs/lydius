using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Non-<c>const</c> fields are automatically initialized to their type's default value by the runtime, so
/// explicitly initializing them to <c>0</c>, <c>false</c>, <c>null</c>, or <c>default</c> is redundant.
/// </summary>
[LydiusRule(
    "csharp/default-field-initializer",
    FindingKind.Sast,
    "Redundant default field initializer",
    Severity.Low,
    "Non-const fields explicitly initialized to their type's default value (0, false, null, default).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3052",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class DefaultFieldInitializerRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var field in root.DescendantNodes().OfType<FieldDeclarationSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (field.Modifiers.Any(m => m.Kind() is SyntaxKind.ConstKeyword or SyntaxKind.ReadOnlyKeyword))
            {
                continue;
            }

            foreach (var variable in field.Declaration.Variables)
            {
                if (variable.Initializer is { Value: var value } initializer && IsDefaultValue(value))
                {
                    yield return new RuleMatch(
                        initializer,
                        $"Remove the redundant default initializer on field '{variable.Identifier.ValueText}'.");
                }
            }
        }
    }

    private static bool IsDefaultValue(ExpressionSyntax value) => value switch
    {
        LiteralExpressionSyntax lit => lit.Kind() switch
        {
            SyntaxKind.NullLiteralExpression => true,
            SyntaxKind.FalseLiteralExpression => true,
            SyntaxKind.DefaultLiteralExpression => true,
            SyntaxKind.NumericLiteralExpression => lit.Token.Value is 0 or 0L or 0U or 0UL or 0f or 0d or 0m,
            SyntaxKind.CharacterLiteralExpression => lit.Token.Value is '\0',
            _ => false,
        },
        DefaultExpressionSyntax => true,
        _ => false,
    };
}
