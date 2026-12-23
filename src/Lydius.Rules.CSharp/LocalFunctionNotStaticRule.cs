using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Local functions that use nothing of the method around them: <c>static</c> says so, and keeps it so.
/// </summary>
[LydiusRule(
    "csharp/local-function-not-static",
    FindingKind.Sast,
    "Local function that could be static",
    Severity.Info,
    "Local functions that use nothing of the method around them: static says so, and keeps it so.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-9415",
    Group = "Performance",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LocalFunctionNotStaticRule : CSharpNodeRule<LocalFunctionStatementSyntax>
{
    protected override RuleMatch? Check(LocalFunctionStatementSyntax node, SemanticModel model, CancellationToken ct) =>
        !node.Modifiers.Any(SyntaxKind.StaticKeyword) && ((SyntaxNode?)node.Body ?? node.ExpressionBody) is { } body && !body.DescendantNodesAndSelf().Any(n => n is ThisExpressionSyntax or BaseExpressionSyntax || n is IdentifierNameSyntax name && name.Parent is not MemberBindingExpressionSyntax && !(name.Parent is MemberAccessExpressionSyntax access && access.Name == name) && Captures(name, node, model, ct)) ? At(node, node.Identifier, "It uses nothing of the method around it. Make it static.") : null;

    private static bool Captures(IdentifierNameSyntax name, LocalFunctionStatementSyntax function, SemanticModel model, CancellationToken ct) => model.GetSymbolInfo(name, ct).Symbol switch
    {
        null => true,
        ILocalSymbol { IsConst: true } => false,
        ILocalSymbol or IParameterSymbol or IRangeVariableSymbol => !model.GetSymbolInfo(name, ct).Symbol!.DeclaringSyntaxReferences.Any(r => function.Span.Contains(r.Span)),
        IMethodSymbol { MethodKind: MethodKind.LocalFunction } local => !local.IsStatic && !SymbolEqualityComparer.Default.Equals(local, model.GetDeclaredSymbol(function, ct)),
        ITypeSymbol or INamespaceSymbol => false,
        var symbol => !symbol.IsStatic,
    };
}
