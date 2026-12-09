using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Path traversal (CWE-22):
/// <list type="bullet">
/// <item>in HTTP handlers, caller-supplied path segments reaching <c>File.*</c>, <c>Directory.*</c>,
/// <c>FileStream</c>, <c>StreamReader/Writer</c> or <c>PhysicalFile</c> without <c>Path.GetFileName</c> or a
/// <c>Path.GetFullPath</c> + <c>StartsWith</c> boundary check;</item>
/// <item>anywhere, <c>ZipArchiveEntry.FullName</c> extracted to disk without a boundary check (Zip Slip).</item>
/// </list>
/// </summary>
[LydiusRule(
    "csharp/path-traversal",
    FindingKind.Sast,
    "Path traversal",
    Severity.High,
    "Request inputs reaching File, Directory, FileStream or PhysicalFile without Path.GetFileName or a GetFullPath + StartsWith check, and ZipArchiveEntry.FullName extracted without a boundary check.",
    HelpUri = "https://cwe.mitre.org/data/definitions/22.html",
    Group = "Injection")]
public sealed class PathTraversalRule : ICSharpRule
{
    private static readonly HashSet<string> FileSinks = new(StringComparer.Ordinal)
    {
        "ReadAllText", "ReadAllTextAsync", "ReadAllBytes", "ReadAllBytesAsync",
        "ReadAllLines", "ReadAllLinesAsync", "ReadLines", "ReadLinesAsync",
        "Open", "OpenRead", "OpenText", "OpenWrite", "Create", "CreateText",
        "WriteAllText", "WriteAllTextAsync", "WriteAllBytes", "WriteAllBytesAsync",
        "WriteAllLines", "WriteAllLinesAsync", "AppendAllText", "AppendAllTextAsync",
        "AppendAllLines", "AppendAllLinesAsync", "AppendText", "Delete", "Copy", "Move",
    };

    private static readonly HashSet<string> DirectorySinks = new(StringComparer.Ordinal)
    {
        "GetFiles", "EnumerateFiles", "GetDirectories", "EnumerateDirectories",
        "GetFileSystemEntries", "EnumerateFileSystemEntries", "CreateDirectory", "Delete", "Move",
    };

    private static readonly string[] StreamTypes =
    [
        "System.IO.FileStream",
        "System.IO.StreamReader",
        "System.IO.StreamWriter",
        "System.IO.FileInfo",
        "System.IO.DirectoryInfo",
    ];

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();

            var sinks = node switch
            {
                InvocationExpressionSyntax invocation => InvocationSinks(invocation, model, ct),
                BaseObjectCreationExpressionSyntax creation => CreationSinks(creation, model, ct),
                _ => [],
            };

            foreach (var (sinkName, pathExpr) in sinks)
            {
                if (HasCanonicalBoundaryCheck(node, model, ct))
                {
                    continue;
                }

                if (UsesUnvalidatedZipEntryPath(pathExpr, model, ct))
                {
                    yield return new RuleMatch(
                        node,
                        $"Archive entry path from ZipArchiveEntry.FullName reaches {sinkName} without verifying it stays inside the destination directory (Zip Slip, CWE-22). Resolve with Path.GetFullPath and check StartsWith on the destination directory plus Path.DirectorySeparatorChar.");
                    break;
                }

                if (WebEndpoint.IsHttpHandler(node, model, ct) && UsesUnvalidatedRequestPath(pathExpr, model, ct))
                {
                    yield return new RuleMatch(
                        node,
                        $"File path passed to {sinkName} uses request input without restricting it to an allowed directory (CWE-22). Strip directory segments with Path.GetFileName, or resolve with Path.GetFullPath and check StartsWith on the base directory plus Path.DirectorySeparatorChar.");
                    break;
                }
            }
        }
    }

    private static IEnumerable<(string Sink, ExpressionSyntax Path)> InvocationSinks(
        InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        if (CallTarget.Of(invocation, model, ct) is not { } call)
        {
            return [];
        }

        if (IsSinkOf(call, "System.IO.File", FileSinks))
        {
            return FileSystemSinks("File", call.Name is "Copy" or "Move", call, invocation, model, ct);
        }

        if (IsSinkOf(call, "System.IO.Directory", DirectorySinks))
        {
            return FileSystemSinks("Directory", call.Name == "Move", call, invocation, model, ct);
        }

        if (IsExtractToFile(call))
        {
            return ExtractDestination(call, invocation) is { } destination ? [("ExtractToFile", destination)] : [];
        }

        if (call.Name == "PhysicalFile" && IsPhysicalFileCall(call, invocation, model, ct)
            && call.Argument(invocation.ArgumentList, "physicalPath", 0) is { } physical)
        {
            return [("PhysicalFile", physical.Expression)];
        }

        return [];
    }

    private static bool IsSinkOf(CallTarget call, string type, HashSet<string> sinks) =>
        call.ContainingType is { } containing && containing.Is(type) && sinks.Contains(call.Name);

    /// <summary>The path arguments of a <c>File</c> or <c>Directory</c> method: the first, and the destination of a copy or move.</summary>
    private static IEnumerable<(string Sink, ExpressionSyntax Path)> FileSystemSinks(
        string type, bool hasDestination, CallTarget call, InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        var arguments = invocation.ArgumentList.Arguments;
        if (arguments is [var first, ..] && IsStringArg(first.Expression, model, ct))
        {
            yield return ($"{type}.{call.Name}", first.Expression);
        }

        if (hasDestination && arguments.Count >= 2 && IsStringArg(arguments[1].Expression, model, ct))
        {
            yield return ($"{type}.{call.Name}", arguments[1].Expression);
        }
    }

    private static bool IsExtractToFile(CallTarget call) =>
        call.Name == "ExtractToFile"
        && (call.ContainingType is not { IsResolved: true } zipType || zipType.Is("System.IO.Compression.ZipFileExtensions"));

    /// <summary>The <c>destinationFileName</c> of <c>entry.ExtractToFile(…)</c> or <c>ZipFileExtensions.ExtractToFile(entry, …)</c>.</summary>
    private static ExpressionSyntax? ExtractDestination(CallTarget call, InvocationExpressionSyntax invocation)
    {
        var isStatic = invocation.Expression is MemberAccessExpressionSyntax { Expression: var r }
            && TypeRef.FromSyntax(r) is { Name: "ZipFileExtensions" };
        return call.Argument(invocation.ArgumentList, "destinationFileName", isStatic ? 1 : 0)?.Expression;
    }

    private static IEnumerable<(string Sink, ExpressionSyntax Path)> CreationSinks(
        BaseObjectCreationExpressionSyntax creation, SemanticModel model, CancellationToken ct)
    {
        if (creation.ArgumentList?.Arguments is not [var first, ..]
            || !IsStringArg(first.Expression, model, ct))
        {
            yield break;
        }

        var type = model.GetTypeInfo(creation, ct).Type;
        var typeRef = TypeRef.From(type) ?? (creation is ObjectCreationExpressionSyntax o ? TypeRef.FromSyntax(o.Type) : null);
        if (typeRef is { } t && t.IsAny(StreamTypes))
        {
            yield return ($"new {t.Name}", first.Expression);
        }
    }

    private static bool IsPhysicalFileCall(CallTarget call, InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        if (call.ContainingType is { IsResolved: true } resolved)
        {
            return resolved.Is("Microsoft.AspNetCore.Mvc.ControllerBase")
                || resolved.Is("Microsoft.AspNetCore.Http.Results")
                || resolved.Is("Microsoft.AspNetCore.Http.TypedResults");
        }

        if (invocation.Expression is MemberAccessExpressionSyntax { Expression: var receiver }
            && TypeRef.FromSyntax(receiver) is { Name: "Results" or "TypedResults" })
        {
            return true;
        }

        return invocation.FirstAncestorOrSelf<ClassDeclarationSyntax>() is { } cls
            && WebEndpoint.IsControllerOrPageType(cls, model, ct);
    }

    private static bool UsesUnvalidatedRequestPath(ExpressionSyntax expression, SemanticModel model, CancellationToken ct, int depth = 0)
    {
        if (depth > 4 || model.GetConstantValue(expression, ct).HasValue || IsSanitizedFileName(expression, model, ct))
        {
            return false;
        }

        switch (expression)
        {
            case ParenthesizedExpressionSyntax p:
                return UsesUnvalidatedRequestPath(p.Expression, model, ct, depth);

            case BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.AddExpression):
                return UsesUnvalidatedRequestPath(binary.Left, model, ct, depth + 1)
                    || UsesUnvalidatedRequestPath(binary.Right, model, ct, depth + 1);

            case InterpolatedStringExpressionSyntax interpolated:
                return interpolated.Contents.OfType<InterpolationSyntax>()
                    .Any(i => UsesUnvalidatedRequestPath(i.Expression, model, ct, depth + 1));

            case InvocationExpressionSyntax invocation when CallTarget.Of(invocation, model, ct) is { } call:
                return PathParts(call, invocation).Any(a => UsesUnvalidatedRequestPath(a.Expression, model, ct, depth + 1));

            case IdentifierNameSyntax id when model.GetSymbolInfo(id, ct).Symbol is ILocalSymbol local:
                return StringFlow.Assignments(local, id, model, ct)
                    .Any(v => UsesUnvalidatedRequestPath(v, model, ct, depth + 1));

            default:
                return WebEndpoint.IsUntrustedInput(expression, model, ct, depth);
        }
    }

    private static bool UsesUnvalidatedZipEntryPath(ExpressionSyntax expression, SemanticModel model, CancellationToken ct, int depth = 0)
    {
        if (depth > 4 || model.GetConstantValue(expression, ct).HasValue || IsSanitizedFileName(expression, model, ct))
        {
            return false;
        }

        switch (expression)
        {
            case ParenthesizedExpressionSyntax p:
                return UsesUnvalidatedZipEntryPath(p.Expression, model, ct, depth);

            case MemberAccessExpressionSyntax { Name.Identifier.ValueText: "FullName" } access:
                return IsZipEntry(access.Expression, model, ct);

            case BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.AddExpression):
                return UsesUnvalidatedZipEntryPath(binary.Left, model, ct, depth + 1)
                    || UsesUnvalidatedZipEntryPath(binary.Right, model, ct, depth + 1);

            case InterpolatedStringExpressionSyntax interpolated:
                return interpolated.Contents.OfType<InterpolationSyntax>()
                    .Any(i => UsesUnvalidatedZipEntryPath(i.Expression, model, ct, depth + 1));

            case InvocationExpressionSyntax invocation when CallTarget.Of(invocation, model, ct) is { } call && IsPathBuilder(call):
                return invocation.ArgumentList.Arguments.Any(a => UsesUnvalidatedZipEntryPath(a.Expression, model, ct, depth + 1));

            case IdentifierNameSyntax localId when model.GetSymbolInfo(localId, ct).Symbol is ILocalSymbol local:
                return StringFlow.Assignments(local, localId, model, ct)
                    .Any(v => UsesUnvalidatedZipEntryPath(v, model, ct, depth + 1));

            default:
                return false;
        }
    }

    /// <summary><c>Path.Combine</c>, <c>Path.Join</c> or <c>Path.GetFullPath</c>: the path holds each argument.</summary>
    private static bool IsPathBuilder(CallTarget call) =>
        call.ContainingType is { } type && type.Is("System.IO.Path") && call.Name is "Combine" or "Join" or "GetFullPath";

    /// <summary>
    /// The arguments that end up in the string a call builds: those of <see cref="IsPathBuilder"/> calls and of
    /// <c>string.Concat</c>, <c>string.Join</c> and <c>string.Format</c> (after the format); none for other calls.
    /// </summary>
    private static IEnumerable<ArgumentSyntax> PathParts(CallTarget call, InvocationExpressionSyntax invocation)
    {
        var arguments = invocation.ArgumentList.Arguments;
        if (IsPathBuilder(call))
        {
            return arguments;
        }

        if (call.ContainingType is { } type && type.Is("System.String") && call.Name is "Format" or "Concat" or "Join")
        {
            return call.Name == "Format" ? arguments.Skip(1) : arguments;
        }

        return [];
    }

    /// <summary>Whether <paramref name="expression"/> is a <c>ZipArchiveEntry</c>, or, unresolved, looks like one by name or declared type.</summary>
    private static bool IsZipEntry(ExpressionSyntax expression, SemanticModel model, CancellationToken ct)
    {
        var owner = model.GetTypeInfo(expression, ct).Type;
        if (TypeRef.From(owner) is { IsResolved: true } resolved)
        {
            return resolved.Is("System.IO.Compression.ZipArchiveEntry");
        }

        if (expression is not IdentifierNameSyntax id)
        {
            return false;
        }

        if (id.Identifier.ValueText is "entry" or "zipEntry" or "archiveEntry")
        {
            return true;
        }

        var sym = model.GetSymbolInfo(id, ct).Symbol;
        return sym?.DeclaringSyntaxReferences.Any(r => r.GetSyntax(ct) is ParameterSyntax { Type: { } t }
            && TypeRef.FromSyntax(t) is { Name: "ZipArchiveEntry" }) == true;
    }

    private static bool IsSanitizedFileName(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        expression is InvocationExpressionSyntax invocation
        && CallTarget.Of(invocation, model, ct) is { Name: "GetFileName" } call
        && (call.ContainingType is not { IsResolved: true } t || t.Is("System.IO.Path"));

    /// <summary>True when the enclosing callable resolves with <c>Path.GetFullPath</c> and checks <c>StartsWith</c> before reaching <paramref name="sink"/>.</summary>
    private static bool HasCanonicalBoundaryCheck(SyntaxNode sink, SemanticModel model, CancellationToken ct)
    {
        var scope = sink.FirstAncestorOrSelf<SyntaxNode>(n => n is BaseMethodDeclarationSyntax or LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax);
        if (scope is null)
        {
            return false;
        }

        var callsGetFullPath = scope.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(i =>
            i.SpanStart < sink.SpanStart
            && CallTarget.Of(i, model, ct) is { Name: "GetFullPath" } c
            && (c.ContainingType is not { IsResolved: true } t || t.Is("System.IO.Path")));

        var checksStartsWith = scope.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(i =>
            i.SpanStart < sink.SpanStart
            && i.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "StartsWith" });

        return callsGetFullPath && checksStartsWith;
    }

    private static bool IsStringArg(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        model.GetTypeInfo(expression, ct).ConvertedType is not { } type
        || type.SpecialType == SpecialType.System_String
        || type.TypeKind == TypeKind.Error;
}
