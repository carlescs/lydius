using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Helpers shared by web-facing rules: recognizing ASP.NET / Minimal API request handlers, parameters and
/// request members that carry caller input, and <c>IsDevelopment()</c>-style environment checks.
/// </summary>
internal static class WebEndpoint
{
    private static readonly HashSet<string> MapMethods = new(StringComparer.Ordinal)
    {
        "MapGet", "MapPost", "MapPut", "MapDelete", "MapPatch", "MapMethods", "Map", "MapFallback",
    };

    private static readonly HashSet<string> RouteAttributes = new(StringComparer.Ordinal)
    {
        "HttpGet", "HttpGetAttribute",
        "HttpPost", "HttpPostAttribute",
        "HttpPut", "HttpPutAttribute",
        "HttpDelete", "HttpDeleteAttribute",
        "HttpPatch", "HttpPatchAttribute",
        "HttpHead", "HttpHeadAttribute",
        "HttpOptions", "HttpOptionsAttribute",
        "Route", "RouteAttribute",
        "AcceptVerbs", "AcceptVerbsAttribute",
    };

    private static readonly HashSet<string> ParameterBindingAttributes = new(StringComparer.Ordinal)
    {
        "FromQuery", "FromQueryAttribute",
        "FromRoute", "FromRouteAttribute",
        "FromBody", "FromBodyAttribute",
        "FromForm", "FromFormAttribute",
        "FromHeader", "FromHeaderAttribute",
        "AsParameters", "AsParametersAttribute",
    };

    private static readonly HashSet<string> RequestMembers = new(StringComparer.Ordinal)
    {
        "Query", "QueryString", "Form", "Headers", "Cookies", "RouteValues", "Path", "PathBase", "Body",
    };

    private static readonly HashSet<string> SafeServiceTypeSuffixes = new(StringComparer.Ordinal)
    {
        "HttpClient", "DbContext", "CancellationToken", "IServiceProvider", "ClaimsPrincipal",
        "IHostEnvironment", "IWebHostEnvironment", "IConfiguration", "TimeProvider",
    };

    private static readonly string[] ControllerBases =
    [
        "Microsoft.AspNetCore.Mvc.ControllerBase",
        "Microsoft.AspNetCore.Mvc.Controller",
        "Microsoft.AspNetCore.Mvc.RazorPages.PageModel",
        "System.Web.Mvc.Controller",
        "System.Web.Http.ApiController",
    ];

    /// <summary>True when <paramref name="node"/> sits inside a controller action, Razor page handler or Minimal API endpoint.</summary>
    public static bool IsHttpHandler(SyntaxNode node, SemanticModel model, CancellationToken ct) =>
        FindHandler(node, model, ct) is not null;

    /// <summary>The enclosing method, local function or Minimal API lambda that handles an HTTP request, if any.</summary>
    public static SyntaxNode? FindHandler(SyntaxNode node, SemanticModel model, CancellationToken ct)
    {
        for (var current = node.Parent; current is not null; current = current.Parent)
        {
            switch (current)
            {
                case AnonymousFunctionExpressionSyntax lambda when IsMappedEndpointLambda(lambda, model, ct):
                    return lambda;

                case MethodDeclarationSyntax method when IsEndpointMethod(method, model, ct):
                    return method;

                case LocalFunctionStatementSyntax local when IsMappedMethodGroup(local.Identifier.ValueText, local.Parent, model, ct):
                    return local;
            }
        }

        return null;
    }

    /// <summary>
    /// True when <paramref name="expression"/> reads caller-controlled request data (an endpoint parameter, a DTO
    /// property on one, <c>Request.Query[…]</c>, <c>IFormFile.FileName</c>, or a local assigned from them).
    /// Safe primitives (<c>int</c>, <c>Guid</c>, <c>bool</c>) and <c>[FromServices]</c> parameters do not count.
    /// </summary>
    public static bool IsUntrustedInput(ExpressionSyntax expression, SemanticModel model, CancellationToken ct, int depth = 0)
    {
        if (depth > 4 || model.GetConstantValue(expression, ct).HasValue
            || expression is InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "nameof" } })
        {
            return false;
        }

        var exprType = model.GetTypeInfo(expression, ct).Type;
        if (IsSafePrimitiveOrService(exprType))
        {
            return false;
        }

        switch (expression)
        {
            case ParenthesizedExpressionSyntax p:
                return IsUntrustedInput(p.Expression, model, ct, depth);

            case CastExpressionSyntax c:
                return IsUntrustedInput(c.Expression, model, ct, depth);

            case PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } s:
                return IsUntrustedInput(s.Operand, model, ct, depth);

            case IdentifierNameSyntax id:
                return IsUntrustedIdentifier(id, model, depth, ct);

            case ElementAccessExpressionSyntax element:
                return IsUntrustedInput(element.Expression, model, ct, depth + 1)
                    || IsHttpRequestMember(element.Expression, model, ct);

            case MemberAccessExpressionSyntax access:
                return IsUntrustedMember(access, model, depth, ct);

            case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ToString", Expression: var receiver } }:
                return IsUntrustedInput(receiver, model, ct, depth + 1);

            case BaseObjectCreationExpressionSyntax { ArgumentList.Arguments: [var first, ..] } creation when IsUri(creation, model, ct):
                return HoldsUntrustedInput(first.Expression, model, depth + 1, ct);

            default:
                return false;
        }
    }

    private static bool IsUntrustedIdentifier(IdentifierNameSyntax id, SemanticModel model, int depth, CancellationToken ct) =>
        model.GetSymbolInfo(id, ct).Symbol switch
        {
            IParameterSymbol parameter => IsUntrustedParameter(parameter, id, model, ct),
            ILocalSymbol local => StringFlow.Assignments(local, id, model, ct).Any(v => HoldsUntrustedInput(v, model, depth + 1, ct)),
            _ => false,
        };

    private static bool IsUntrustedMember(MemberAccessExpressionSyntax access, SemanticModel model, int depth, CancellationToken ct)
    {
        if (IsHttpRequestMember(access, model, ct) || IsFormFileName(access, model, ct))
        {
            return true;
        }

        // A string/Uri property on an endpoint parameter DTO (e.g. request.CallbackUrl), or .ToString() on query values.
        return access.Name.Identifier.ValueText is not ("Length" or "Count" or "HasValue")
            && IsUntrustedInput(access.Expression, model, ct, depth + 1);
    }

    private static bool IsUri(BaseObjectCreationExpressionSyntax creation, SemanticModel model, CancellationToken ct) =>
        TypeRef.From(model.GetTypeInfo(creation, ct).Type) is { } type && type.Is("System.Uri");

    /// <summary>Whether <paramref name="expression"/> is, or contains, untrusted request input.</summary>
    private static bool HoldsUntrustedInput(ExpressionSyntax expression, SemanticModel model, int depth, CancellationToken ct) =>
        IsUntrustedInput(expression, model, ct, depth) || ContainsUntrustedInput(expression, model, ct, depth);

    /// <summary>True when any sub-expression of <paramref name="expression"/> is untrusted request input.</summary>
    public static bool ContainsUntrustedInput(ExpressionSyntax expression, SemanticModel model, CancellationToken ct, int depth = 0)
    {
        if (depth > 4 || model.GetConstantValue(expression, ct).HasValue)
        {
            return false;
        }

        return IsUntrustedInput(expression, model, ct, depth)
            || expression.DescendantNodes().OfType<ExpressionSyntax>()
                .Any(child => child is IdentifierNameSyntax or MemberAccessExpressionSyntax or ElementAccessExpressionSyntax
                    && IsUntrustedInput(child, model, ct, depth + 1));
    }

    /// <summary>True when <paramref name="node"/> only runs under a development/environment or debugger check.</summary>
    public static bool IsInDevelopmentCheck(SyntaxNode node)
    {
        for (var current = node; current is not null and not MemberDeclarationSyntax; current = current.Parent)
        {
            if ((current.Parent is IfStatementSyntax ifStmt && IsGatedBy(ifStmt, node))
                || (current is BlockSyntax block && FollowsExitingGuard(block, node)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>True when <paramref name="node"/> is in the branch of <paramref name="ifStmt"/> that runs in development.</summary>
    private static bool IsGatedBy(IfStatementSyntax ifStmt, SyntaxNode node)
    {
        if (ifStmt.Statement.Span.Contains(node.Span) && MentionsEnvironmentGate(ifStmt.Condition, negated: false))
        {
            return true;
        }

        return ifStmt.Else?.Span.Contains(node.Span) == true && MentionsEnvironmentGate(ifStmt.Condition, negated: true);
    }

    /// <summary>True when a statement before <paramref name="node"/> in <paramref name="block"/> leaves unless in development.</summary>
    private static bool FollowsExitingGuard(BlockSyntax block, SyntaxNode node) =>
        block.Statements
            .TakeWhile(statement => statement.SpanStart < node.SpanStart)
            .Any(statement => statement is IfStatementSyntax guard
                && MentionsEnvironmentGate(guard.Condition, negated: true)
                && UnconditionallyExits(guard.Statement));

    /// <summary>Checks whether a class declaration is an ASP.NET controller or Razor page model.</summary>
    public static bool IsControllerOrPageType(ClassDeclarationSyntax typeDecl, SemanticModel model, CancellationToken ct)
    {
        if (HasAttribute(typeDecl.AttributeLists, "ApiController", "ApiControllerAttribute", "Controller", "ControllerAttribute"))
        {
            return true;
        }

        if (model.GetDeclaredSymbol(typeDecl, ct) is INamedTypeSymbol symbol)
        {
            if (TypeRef.SelfAndBases(symbol).Any(t => t.IsAny(ControllerBases)))
            {
                return true;
            }
        }

        if (typeDecl.Identifier.ValueText.EndsWith("Controller", StringComparison.Ordinal)
            && !HasResolvedNonControllerBase(typeDecl, model, ct))
        {
            return true;
        }

        return typeDecl.BaseList?.Types.Any(b => TypeRef.FromSyntax(b.Type) is { Name: var n }
            && (n.EndsWith("Controller", StringComparison.Ordinal) || n is "ControllerBase" or "PageModel")) == true;
    }

    public static bool HasAttribute(SyntaxList<AttributeListSyntax> lists, params ReadOnlySpan<string> names)
    {
        foreach (var list in lists)
        {
            foreach (var attribute in list.Attributes)
            {
                if (TypeRef.FromSyntax(attribute.Name) is { Name: var written })
                {
                    foreach (var candidate in names)
                    {
                        if (written == candidate)
                        {
                            return true;
                        }
                    }
                }
            }
        }

        return false;
    }

    private static bool HasResolvedNonControllerBase(ClassDeclarationSyntax typeDecl, SemanticModel model, CancellationToken ct)
    {
        if (typeDecl.BaseList is null || model.GetDeclaredSymbol(typeDecl, ct) is not { BaseType: { } baseType })
        {
            return false;
        }

        return baseType.TypeKind != TypeKind.Error
            && baseType.SpecialType != SpecialType.System_Object
            && !TypeRef.SelfAndBases(baseType).Any(t => t.IsAny(ControllerBases));
    }

    private static bool IsMappedEndpointLambda(AnonymousFunctionExpressionSyntax lambda, SemanticModel model, CancellationToken ct) =>
        lambda.Parent is ArgumentSyntax { Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax invocation } }
        && IsMapCall(invocation, model, ct);

    private static bool IsMappedMethodGroup(string name, SyntaxNode? scope, SemanticModel model, CancellationToken ct) =>
        scope?.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(i =>
            IsMapCall(i, model, ct)
            && i.ArgumentList.Arguments.Any(a => a.Expression is IdentifierNameSyntax id && id.Identifier.ValueText == name)) == true;

    private static bool IsMapCall(InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        if (CallTarget.Of(invocation, model, ct) is not { } call || !MapMethods.Contains(call.Name))
        {
            return false;
        }

        return call.ContainingType is not { IsResolved: true } type
            || type.Namespace?.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) == true;
    }

    private static bool IsEndpointMethod(MethodDeclarationSyntax method, SemanticModel model, CancellationToken ct)
    {
        if (method.AttributeLists.SelectMany(l => l.Attributes)
            .Any(a => TypeRef.FromSyntax(a.Name) is { Name: var n } && RouteAttributes.Contains(n)))
        {
            return true;
        }

        if (method.ParameterList.Parameters.SelectMany(p => p.AttributeLists).SelectMany(l => l.Attributes)
            .Any(a => TypeRef.FromSyntax(a.Name) is { Name: var n } && ParameterBindingAttributes.Contains(n)))
        {
            return true;
        }

        if (method.ParameterList.Parameters.Any(p => IsHttpContextOrFormFileType(p.Type, model, ct)))
        {
            return true;
        }

        if (method.Modifiers.Any(SyntaxKind.PublicKeyword) && !method.Modifiers.Any(SyntaxKind.StaticKeyword)
            && method.Parent is ClassDeclarationSyntax typeDecl
            && IsControllerOrPageType(typeDecl, model, ct))
        {
            return true;
        }

        return IsMappedMethodGroup(method.Identifier.ValueText, method.Parent, model, ct);
    }

    private static bool IsHttpContextOrFormFileType(TypeSyntax? typeSyntax, SemanticModel model, CancellationToken ct)
    {
        if (typeSyntax is null)
        {
            return false;
        }

        var type = model.GetTypeInfo(typeSyntax, ct).Type;
        if (TypeRef.From(type) is { IsResolved: true } resolved)
        {
            return resolved.Is("Microsoft.AspNetCore.Http.HttpContext")
                || resolved.Is("Microsoft.AspNetCore.Http.HttpRequest")
                || resolved.Is("Microsoft.AspNetCore.Http.IFormFile")
                || resolved.Is("Microsoft.AspNetCore.Http.IFormFileCollection")
                || resolved.Is("System.Web.HttpContext")
                || resolved.Is("System.Web.HttpRequest")
                || resolved.Is("System.Web.HttpRequestBase");
        }

        return TypeRef.FromSyntax(typeSyntax) is { Name: "HttpContext" or "HttpRequest" or "HttpRequestBase" or "IFormFile" or "IFormFileCollection" };
    }

    private static bool IsUntrustedParameter(IParameterSymbol parameter, SyntaxNode usage, SemanticModel model, CancellationToken ct)
    {
        foreach (var reference in parameter.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax(ct) is ParameterSyntax syntax)
            {
                if (HasAttribute(syntax.AttributeLists, "FromServices", "FromServicesAttribute"))
                {
                    return false;
                }

                if (syntax.Type is not null && TypeRef.FromSyntax(syntax.Type) is { Name: var written } && IsServiceName(written))
                {
                    return false;
                }

                // Must belong to the enclosing HTTP handler itself.
                var handler = FindHandler(usage, model, ct);
                if (handler is not null && handler.Span.Contains(syntax.Span))
                {
                    return !IsSafePrimitiveOrService(parameter.Type);
                }
            }
        }

        return false;
    }

    private static readonly HashSet<SpecialType> SafeSpecialTypes =
    [
        SpecialType.System_Boolean,
        SpecialType.System_Byte, SpecialType.System_SByte,
        SpecialType.System_Int16, SpecialType.System_UInt16,
        SpecialType.System_Int32, SpecialType.System_UInt32,
        SpecialType.System_Int64, SpecialType.System_UInt64,
        SpecialType.System_Decimal, SpecialType.System_Double, SpecialType.System_Single,
        SpecialType.System_DateTime,
    ];

    private static readonly string[] SafeValueTypes = ["System.Guid", "System.DateTimeOffset", "System.DateOnly", "System.TimeOnly"];

    private static bool IsSafePrimitiveOrService(ITypeSymbol? type)
    {
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var inner] })
        {
            type = inner;
        }

        return type is not null
            && (type.TypeKind == TypeKind.Enum
                || SafeSpecialTypes.Contains(type.SpecialType)
                || TypeRef.From(type) is { } typeRef && (typeRef.IsAny(SafeValueTypes) || IsServiceName(typeRef.Name)));
    }

    private static bool IsServiceName(string name) =>
        SafeServiceTypeSuffixes.Contains(name)
        || name.StartsWith("ILogger", StringComparison.Ordinal)
        || name.EndsWith("DbContext", StringComparison.Ordinal)
        || name.EndsWith("Service", StringComparison.Ordinal)
        || name.EndsWith("Repository", StringComparison.Ordinal);

    private static bool IsHttpRequestMember(ExpressionSyntax expression, SemanticModel model, CancellationToken ct)
    {
        if (expression is not MemberAccessExpressionSyntax access || !RequestMembers.Contains(access.Name.Identifier.ValueText))
        {
            return false;
        }

        var owner = model.GetTypeInfo(access.Expression, ct).Type;
        if (TypeRef.From(owner) is { IsResolved: true } resolved)
        {
            return resolved.Is("Microsoft.AspNetCore.Http.HttpRequest")
                || resolved.Is("System.Web.HttpRequest")
                || resolved.Is("System.Web.HttpRequestBase");
        }

        return access.Expression is IdentifierNameSyntax { Identifier.ValueText: "Request" or "request" or "req" }
            || access.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Request" };
    }

    private static bool IsFormFileName(MemberAccessExpressionSyntax access, SemanticModel model, CancellationToken ct)
    {
        if (access.Name.Identifier.ValueText != "FileName")
        {
            return false;
        }

        var owner = model.GetTypeInfo(access.Expression, ct).Type;
        if (TypeRef.From(owner) is { IsResolved: true } resolved)
        {
            return resolved.Is("Microsoft.AspNetCore.Http.IFormFile")
                || resolved.Is("System.Web.HttpPostedFile")
                || resolved.Is("System.Web.HttpPostedFileBase");
        }

        if (access.Expression is IdentifierNameSyntax id && model.GetSymbolInfo(id, ct).Symbol is IParameterSymbol p)
        {
            return p.DeclaringSyntaxReferences.Any(r => r.GetSyntax(ct) is ParameterSyntax { Type: { } t }
                && TypeRef.FromSyntax(t) is { Name: "IFormFile" or "HttpPostedFile" or "HttpPostedFileBase" });
        }

        return false;
    }

    private static bool MentionsEnvironmentGate(ExpressionSyntax condition, bool negated)
    {
        while (condition is ParenthesizedExpressionSyntax p)
        {
            condition = p.Expression;
        }

        if (condition is PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.LogicalNotExpression, Operand: var operand })
        {
            return MentionsEnvironmentGate(operand, !negated);
        }

        if (!negated && condition is BinaryExpressionSyntax { RawKind: (int)SyntaxKind.LogicalAndExpression or (int)SyntaxKind.LogicalOrExpression } binary)
        {
            return MentionsEnvironmentGate(binary.Left, false) || MentionsEnvironmentGate(binary.Right, false);
        }

        if (!negated)
        {
            return IsEnvironmentPositiveCall(condition);
        }

        return false;
    }

    private static bool IsEnvironmentPositiveCall(ExpressionSyntax expression) => expression switch
    {
        InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "IsDevelopment" or "IsStaging" or "IsEnvironment" } } => true,
        MemberAccessExpressionSyntax { Name.Identifier.ValueText: "IsAttached", Expression: IdentifierNameSyntax { Identifier.ValueText: "Debugger" } } => true,
        MemberAccessExpressionSyntax { Name.Identifier.ValueText: "IsAttached", Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Debugger" } } => true,
        _ => false,
    };

    private static bool UnconditionallyExits(StatementSyntax statement) => statement switch
    {
        ReturnStatementSyntax or ThrowStatementSyntax => true,
        BlockSyntax { Statements: [.., ReturnStatementSyntax or ThrowStatementSyntax] } => true,
        _ => false,
    };
}
