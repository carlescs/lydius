using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Unrestricted file upload (CWE-434): saving an <c>IFormFile</c> or <c>HttpPostedFile</c> using its
/// caller-supplied <c>FileName</c> (or <c>Path.GetExtension(file.FileName)</c>) without checking the extension
/// against an allowlist in the same callable.
/// </summary>
[LydiusRule(
    "csharp/unrestricted-file-upload",
    FindingKind.Sast,
    "Unrestricted file upload",
    Severity.High,
    "Uploaded IFormFile or HttpPostedFile saved using its client-supplied FileName without checking the file extension against an allowlist.",
    HelpUri = "https://cwe.mitre.org/data/definitions/434.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class UnrestrictedFileUploadRule : ICSharpRule
{
    private static readonly string[] UploadedFileTypes =
    [
        "Microsoft.AspNetCore.Http.IFormFile",
        "System.Web.HttpPostedFile",
        "System.Web.HttpPostedFileBase",
    ];

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();

            if (CallTarget.Of(invocation, model, ct) is not { Name: "CopyTo" or "CopyToAsync" or "SaveAs" } call
                || invocation.Expression is not MemberAccessExpressionSyntax { Expression: var fileReceiver }
                || !IsUploadedFile(call, fileReceiver, model, ct))
            {
                continue;
            }

            var scope = invocation.FirstAncestorOrSelf<SyntaxNode>(
                n => n is BaseMethodDeclarationSyntax or LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax);
            if (scope is null)
            {
                continue;
            }

            if (!ReadsClientFileName(scope, fileReceiver, model, ct))
            {
                continue;
            }

            if (ValidatesFileType(scope, model, ct))
            {
                continue;
            }

            yield return new RuleMatch(
                invocation,
                $"Uploaded file is saved via {call.Name} using its client-supplied FileName without validating the file extension against an allowlist (CWE-434). Check Path.GetExtension against allowed extensions and store files under a generated name outside the web root.");
        }
    }

    private static bool IsUploadedFile(CallTarget call, ExpressionSyntax receiver, SemanticModel model, CancellationToken ct)
    {
        if (call.ContainingType is { IsResolved: true } resolved)
        {
            return resolved.IsAny(UploadedFileTypes) || call.ReceiverTypes.Any(r => r.IsAny(UploadedFileTypes));
        }

        if (call.ReceiverTypes.Any(r => r.Name is "IFormFile" or "HttpPostedFile" or "HttpPostedFileBase"))
        {
            return true;
        }

        if (receiver is IdentifierNameSyntax id && model.GetSymbolInfo(id, ct).Symbol is { } sym)
        {
            return sym.DeclaringSyntaxReferences.Any(r => r.GetSyntax(ct) switch
            {
                ParameterSyntax { Type: { } t } => TypeRef.FromSyntax(t) is { Name: "IFormFile" or "HttpPostedFile" or "HttpPostedFileBase" },
                VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Type: var t } } => TypeRef.FromSyntax(t) is { Name: "IFormFile" or "HttpPostedFile" or "HttpPostedFileBase" },
                _ => false,
            });
        }

        return false;
    }

    private static bool ReadsClientFileName(SyntaxNode scope, ExpressionSyntax receiver, SemanticModel model, CancellationToken ct)
    {
        var fileSymbol = model.GetSymbolInfo(receiver, ct).Symbol;
        foreach (var access in scope.DescendantNodes().OfType<MemberAccessExpressionSyntax>())
        {
            if (access.Name.Identifier.ValueText != "FileName")
            {
                continue;
            }

            if (fileSymbol is not null
                ? SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(access.Expression, ct).Symbol, fileSymbol)
                : access.Expression.ToString() == receiver.ToString())
            {
                return true;
            }
        }

        return false;
    }

    private static bool ValidatesFileType(SyntaxNode scope, SemanticModel model, CancellationToken ct)
    {
        // Collect locals initialized from Path.GetExtension(...) so checks like allowed.Contains(ext) count.
        var extensionLocals = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        foreach (var declarator in scope.DescendantNodes().OfType<VariableDeclaratorSyntax>())
        {
            if (declarator.Initializer?.Value is { } init && ContainsGetExtension(init, model, ct)
                && model.GetDeclaredSymbol(declarator, ct) is { } sym)
            {
                extensionLocals.Add(sym);
            }
        }

        foreach (var node in scope.DescendantNodes())
        {
            switch (node)
            {
                case IfStatementSyntax ifStmt when MentionsExtensionOrFileCheck(ifStmt.Condition, extensionLocals, model, ct):
                    return true;

                case SwitchStatementSyntax switchStmt when MentionsExtensionOrFileCheck(switchStmt.Expression, extensionLocals, model, ct):
                    return true;

                case SwitchExpressionSyntax switchExpr when MentionsExtensionOrFileCheck(switchExpr.GoverningExpression, extensionLocals, model, ct):
                    return true;

                case ConditionalExpressionSyntax cond when MentionsExtensionOrFileCheck(cond.Condition, extensionLocals, model, ct):
                    return true;
            }
        }

        return false;
    }

    private static bool MentionsExtensionOrFileCheck(
        ExpressionSyntax condition, HashSet<ISymbol> extensionLocals, SemanticModel model, CancellationToken ct)
    {
        if (ContainsGetExtension(condition, model, ct))
        {
            return true;
        }

        foreach (var id in condition.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>())
        {
            if (model.GetSymbolInfo(id, ct).Symbol is { } sym && extensionLocals.Contains(sym))
            {
                return true;
            }
        }

        return condition.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>().Any(i =>
            i.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "EndsWith", Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "FileName" } });
    }

    private static bool ContainsGetExtension(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        expression.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>().Any(i =>
            CallTarget.Of(i, model, ct) is { Name: "GetExtension" } c
            && (c.ContainingType is not { IsResolved: true } t || t.Is("System.IO.Path")));
}
