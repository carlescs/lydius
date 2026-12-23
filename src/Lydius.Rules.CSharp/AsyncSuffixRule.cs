using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Methods that return a task and are not named <c>…Async</c>, and methods named so that do not (tests, overrides,
/// entry points and controller actions are left out).
/// </summary>
[LydiusRule(
    "csharp/async-suffix",
    FindingKind.Sast,
    "Async method without the Async suffix",
    Severity.Low,
    "Methods that return a task and are not named …Async, and methods named so that do not (tests, overrides, entry points and controller actions are left out).",
    HelpUri = "https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/task-asynchronous-programming-model",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class AsyncSuffixRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (Facts.IsTest(node) || node.Has(SyntaxKind.OverrideKeyword) || node.ExplicitInterfaceSpecifier is not null || node.Identifier.ValueText == "Main" || node.AttributeLists.Count > 0
            || model.GetDeclaredSymbol(node, ct) is not { } symbol || MethodSymbols.ImplementsInterface(symbol) || symbol.ReturnType.TypeKind == TypeKind.Error)
        {
            return null;
        }

        var isAsync = symbol.ReturnType.Name is "Task" or "ValueTask" or "IAsyncEnumerable";
        var name = node.Identifier.ValueText;
        if (isAsync == name.EndsWith("Async", StringComparison.Ordinal))
        {
            return null;
        }

        return At(node, node.Identifier, isAsync ? $"{name} returns a task: name it {name}Async so callers know to await it." : $"{name} does not return a task. Drop the Async suffix.");
    }
}
