using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Disposable objects a method creates and never disposes: a local initialized with <c>new X(…)</c> (or
/// <c>File.OpenRead(…)</c>…) without <c>using</c> that is only ever used through its members, and objects used once
/// and dropped (<c>new StreamReader(path).ReadToEnd()</c>, <c>new Timer(…);</c>). The handle, socket or buffer stays
/// held until a finalizer runs, if one ever does.
/// <para>
/// A local that is disposed anywhere in the method (also in a <c>finally</c>), returned, passed to another method,
/// stored, captured by a lambda, reassigned, or asked for another disposable (<c>handler.CreateClient()</c>,
/// <c>new Builder().Build()</c>, which may take it over) is not reported: its ownership moved, or its lifetime is longer than
/// the method. Types whose <c>Dispose</c> releases nothing (<c>MemoryStream</c>, <c>StringReader</c>, <c>DataTable</c>,
/// <c>Task</c>, a <c>CancellationTokenSource</c> without a timeout) are left alone.
/// </para>
/// </summary>
[LydiusRule(
    "csharp/undisposed-local",
    FindingKind.Sast,
    "Undisposed object",
    Severity.Low,
    "Disposable objects a method creates and never disposes: locals without using that are not returned or passed on, and objects used once and dropped.",
    HelpUri = "https://cwe.mitre.org/data/definitions/772.html",
    Group = "Reliability")]
public sealed class UndisposedLocalRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            switch (node)
            {
                case LocalDeclarationStatementSyntax declaration when declaration.UsingKeyword.IsKind(SyntaxKind.None):
                    foreach (var variable in declaration.Declaration.Variables)
                    {
                        if (Disposables.OwnedCreation(variable.Initializer?.Value, model, ct) is { } type
                            && model.GetDeclaredSymbol(variable, ct) is ILocalSymbol local
                            && NeverDisposed(local, declaration, model, ct))
                        {
                            yield return new RuleMatch(variable,
                                $"'{local.Name}' ({Disposables.Display(type)}) is created here and never disposed, so what it holds is released only by the finalizer, if at all (CWE-772). Declare it with 'using'.");
                        }
                    }

                    break;

                case BaseObjectCreationExpressionSyntax creation when Dropped(creation, model, ct) is { } how
                    && Disposables.OwnedCreation(creation, model, ct) is { } created:
                    yield return new RuleMatch(creation,
                        $"This {Disposables.Display(created)} is {how} and never disposed, so what it holds is released only by the finalizer, if at all (CWE-772). Put it in a 'using' variable.");
                    break;
            }
        }
    }

    /// <summary><c>new X().Member</c> or <c>new X();</c>: nothing keeps the object to dispose it later.</summary>
    private static string? Dropped(BaseObjectCreationExpressionSyntax creation, SemanticModel model, CancellationToken ct)
    {
        SyntaxNode node = creation;
        while (node.Parent is ParenthesizedExpressionSyntax parent)
        {
            node = parent;
        }

        return node.Parent switch
        {
            MemberAccessExpressionSyntax access when access.Expression == node && !Disposables.HandsOver(node, model, ct) => "used once",
            ConditionalAccessExpressionSyntax conditional when conditional.Expression == node && !Disposables.HandsOver(node, model, ct) => "used once",
            ExpressionStatementSyntax => "created and dropped",
            _ => null,
        };
    }

    private static bool NeverDisposed(ILocalSymbol local, LocalDeclarationStatementSyntax declaration, SemanticModel model, CancellationToken ct)
    {
        var function = AsyncCode.EnclosingFunction(declaration);
        var scope = (SyntaxNode?)function ?? declaration.Parent!;
        foreach (var reference in scope.DescendantNodes().OfType<IdentifierNameSyntax>())
        {
            if (reference.Identifier.ValueText != local.Name
                || !SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(reference, ct).Symbol, local))
            {
                continue;
            }

            // Captured by a lambda or a local function: it may outlive the method.
            if (AsyncCode.EnclosingFunction(reference) != function
                || Disposables.UseAt(reference) is not Disposables.Use.Receiver
                || Disposables.HandsOver(reference, model, ct))
            {
                return false;
            }
        }

        return true;
    }
}
