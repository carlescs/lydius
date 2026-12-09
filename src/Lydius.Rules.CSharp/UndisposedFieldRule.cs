using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Instance fields (and auto-properties) holding a disposable object the class creates itself, which nothing
/// disposes: either the class does not implement <c>IDisposable</c>/<c>IAsyncDisposable</c>, so its owner cannot
/// release what it holds, or its <c>Dispose</c>, <c>DisposeAsync</c> or <c>Close</c> methods never touch the field.
/// <para>
/// Objects the class is given (constructor parameters, injected services) are not its to dispose and are not
/// reported, nor are static fields (they live as long as the process), fields passed on to something else (which
/// may dispose them), and types whose <c>Dispose</c> releases nothing (see <see cref="UndisposedLocalRule"/>).
/// Partial classes are read across all their files.
/// </para>
/// </summary>
[LydiusRule(
    "csharp/undisposed-field",
    FindingKind.Sast,
    "Undisposed field",
    Severity.Low,
    "Disposable fields a class creates itself that nothing disposes, because the class is not IDisposable or its Dispose leaves them out.",
    HelpUri = "https://cwe.mitre.org/data/definitions/404.html",
    Group = "Reliability")]
public sealed class UndisposedFieldRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var declaration in root.DescendantNodes().OfType<TypeDeclarationSyntax>())
        {
            if (declaration is not (ClassDeclarationSyntax or RecordDeclarationSyntax { ClassOrStructKeyword.RawKind: not (int)SyntaxKind.StructKeyword })
                || declaration.Modifiers.Any(SyntaxKind.StaticKeyword)
                || model.GetDeclaredSymbol(declaration, ct) is not { } type)
            {
                continue;
            }

            var members = Members(declaration, model, ct).ToList();
            if (members.Count == 0)
            {
                continue;
            }

            var parts = type.DeclaringSyntaxReferences.Select(r => r.GetSyntax(ct)).OfType<TypeDeclarationSyntax>().ToList();
            var disposable = Disposables.IsDisposable(type);
            foreach (var (node, symbol, initializer) in members)
            {
                if (UndisposedCreation(symbol, initializer, parts, root, model, ct) is not { } created)
                {
                    continue;
                }

                var what = $"'{symbol.Name}' ({Disposables.Display(created)})";
                yield return disposable
                    ? new RuleMatch(node, $"{what} is created by {type.Name} but its Dispose method never disposes it, so what it holds outlives the object (CWE-404). Dispose it in Dispose (or DisposeAsync).")
                    : new RuleMatch(node, $"{what} is created by {type.Name}, which does not implement IDisposable, so nothing can release what it holds (CWE-404). Implement IDisposable and dispose it there.");
            }
        }
    }

    /// <summary>
    /// What the class creates and stores in <paramref name="symbol"/> (in its initializer or an assignment in any part of
    /// the class), when no Dispose method disposes it and it never escapes; null otherwise.
    /// </summary>
    private static ITypeSymbol? UndisposedCreation(
        ISymbol symbol, ExpressionSyntax? initializer, List<TypeDeclarationSyntax> parts, SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        var created = Disposables.OwnedCreation(initializer, model, ct);
        foreach (var part in parts)
        {
            var partModel = part.SyntaxTree == root.SyntaxTree ? model : model.Compilation.GetSemanticModel(part.SyntaxTree);
            var references = part.DescendantNodes().OfType<IdentifierNameSyntax>()
                .Where(reference => reference.Identifier.ValueText == symbol.Name
                    && SymbolEqualityComparer.Default.Equals(partModel.GetSymbolInfo(reference, ct).Symbol, symbol));
            foreach (var reference in references)
            {
                switch (Disposables.UseAt(reference))
                {
                    case Disposables.Use.Assigned:
                        var assignment = (AssignmentExpressionSyntax)(reference.Parent is AssignmentExpressionSyntax a ? a : reference.Parent!.Parent!);
                        created ??= Disposables.OwnedCreation(assignment.Right, partModel, ct);
                        break;
                    case Disposables.Use.Disposed when InDisposeMethod(reference):
                    case Disposables.Use.Escapes:
                        return null;
                }
            }
        }

        return created;
    }

    /// <summary>Instance fields and auto-properties declared in this part, with their initializers.</summary>
    private static IEnumerable<(SyntaxNode Node, ISymbol Symbol, ExpressionSyntax? Initializer)> Members(TypeDeclarationSyntax declaration, SemanticModel model, CancellationToken ct)
    {
        foreach (var member in declaration.Members)
        {
            switch (member)
            {
                case FieldDeclarationSyntax field when !field.Modifiers.Any(SyntaxKind.StaticKeyword) && !field.Modifiers.Any(SyntaxKind.ConstKeyword):
                    foreach (var variable in field.Declaration.Variables)
                    {
                        if (model.GetDeclaredSymbol(variable, ct) is IFieldSymbol symbol && Candidate(symbol.Type))
                        {
                            yield return (variable, symbol, variable.Initializer?.Value);
                        }
                    }

                    break;

                case PropertyDeclarationSyntax property when !property.Modifiers.Any(SyntaxKind.StaticKeyword)
                    && property.AccessorList is { } accessors && accessors.Accessors.All(a => a.Body is null && a.ExpressionBody is null)
                    && model.GetDeclaredSymbol(property, ct) is { } symbol && Candidate(symbol.Type):
                    yield return (property, symbol, property.Initializer?.Value);
                    break;
            }
        }
    }

    private static bool Candidate(ITypeSymbol type) => type.TypeKind != TypeKind.Error && Disposables.IsDisposable(type);

    private static bool InDisposeMethod(SyntaxNode reference) =>
        reference.Ancestors().OfType<MethodDeclarationSyntax>().FirstOrDefault() is { } method
        && (method.Identifier.ValueText.Contains("Dispose", StringComparison.Ordinal) || method.Identifier.ValueText.Contains("Close", StringComparison.Ordinal));
}
