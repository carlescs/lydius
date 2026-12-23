using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Static fields whose initializer reads a static field declared further down in the class: it still has its default
/// value then.
/// </summary>
[LydiusRule(
    "csharp/static-field-order",
    FindingKind.Sast,
    "Static field initialized from a later one",
    Severity.Medium,
    "Static fields whose initializer reads a static field declared further down in the class: it still has its default value then.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3263",
    Group = "Reliability")]
public sealed class StaticFieldOrderRule : CSharpNodeRule<VariableDeclaratorSyntax>
{
    protected override RuleMatch? Check(VariableDeclaratorSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.Initializer is not { } initializer || node.Parent?.Parent is not FieldDeclarationSyntax { Parent: TypeDeclarationSyntax type } field
            || !field.Has(SyntaxKind.StaticKeyword))
        {
            return null;
        }

        foreach (var name in Facts.OwnNodes(initializer).OfType<IdentifierNameSyntax>())
        {
            if (name.Ancestors().Any(a => a is InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "nameof" } })
                || model.GetSymbolInfo(name, ct).Symbol is not IFieldSymbol { IsStatic: true, IsConst: false } read
                || read.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(ct) is not VariableDeclaratorSyntax { Initializer: not null } declaration
                || declaration.Parent?.Parent?.Parent != type || declaration.SpanStart <= node.SpanStart)
            {
                continue;
            }

            return At(name, $"{read.Name} is declared after {node.Identifier.ValueText}, so it is not initialized yet when this reads it. Declare it first.");
        }

        return null;
    }
}
