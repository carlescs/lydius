using System.Text.RegularExpressions;
using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Cross-site scripting (CWE-79): HTML assembled from unencoded runtime values and rendered via
/// <c>IHtmlHelper.Raw</c>, <c>HtmlString</c>, Blazor's <c>MarkupString</c>, <c>Results.Content(…, "text/html")</c>,
/// <c>ControllerBase.Content(…, "text/html")</c> or <c>HttpResponse.WriteAsync</c> (High); and non-constant
/// unencoded variables passed directly to <c>Html.Raw</c>, <c>HtmlString</c> or <c>MarkupString</c> (Medium).
/// </summary>
[LydiusRule(
    "csharp/xss",
    FindingKind.Sast,
    "Cross-site scripting",
    Severity.High,
    "HTML built from unencoded runtime values in Html.Raw, HtmlString, MarkupString, Content(..., \"text/html\") or Response.WriteAsync, and unencoded variables rendered raw (Medium).",
    HelpUri = "https://cwe.mitre.org/data/definitions/79.html",
    Group = "Injection")]
public sealed partial class XssRule : ICSharpRule
{
    private static readonly string[] RawHtmlTypes =
    [
        "Microsoft.AspNetCore.Html.HtmlString",
        "System.Web.HtmlString",
        "Microsoft.AspNetCore.Components.MarkupString",
    ];

    private static readonly string[] HtmlHelpers =
    [
        "Microsoft.AspNetCore.Mvc.Rendering.IHtmlHelper",
        "System.Web.Mvc.HtmlHelper",
    ];

    private static readonly string[] Encoders =
    [
        "System.Net.WebUtility",
        "System.Web.HttpUtility",
        "System.Web.Security.AntiXss.AntiXssEncoder",
        "System.Text.Encodings.Web.HtmlEncoder",
        "System.Text.Encodings.Web.TextEncoder",
    ];

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();

            var match = node switch
            {
                InvocationExpressionSyntax invocation => CheckInvocation(invocation, model, ct),
                BaseObjectCreationExpressionSyntax creation => CheckCreation(creation, model, ct),
                CastExpressionSyntax cast => CheckCast(cast, model, ct),
                _ => null,
            };

            if (match is not null)
            {
                yield return match;
            }
        }
    }

    private static RuleMatch? CheckInvocation(InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        if (CallTarget.Of(invocation, model, ct) is not { } call)
        {
            return null;
        }

        if (call.Name == "Raw" && invocation.ArgumentList.Arguments is [var rawArg] && IsHtmlHelper(call, invocation))
        {
            return GradeRawSink(invocation, "Html.Raw", rawArg.Expression, model, ct);
        }

        if (call.Name == "Content" && HtmlContentArgument(call, invocation, model, ct) is var (sinkName, content))
        {
            return UnencodedHowBuilt(content, model, ct) is { } how
                ? new RuleMatch(
                    invocation,
                    $"HTML returned by {sinkName} is built with {how} without encoding, allowing script injection (CWE-79). Encode runtime values with WebUtility.HtmlEncode or HtmlEncoder.Default.Encode.")
                : null;
        }

        if (call.Name is "WriteAsync" or "Write" && ResponseWriteArgument(call, invocation, model, ct) is { } body)
        {
            if (UnencodedHowBuilt(body, model, ct) is { } how
                && (ContainsHtmlTag(body, model, ct) || SetsHtmlContentType(invocation)))
            {
                return new RuleMatch(
                    invocation,
                    $"HTML written to the HTTP response via {call.Name} is built with {how} without encoding, allowing script injection (CWE-79). Encode runtime values with WebUtility.HtmlEncode or HtmlEncoder.Default.Encode.");
            }
        }

        return null;
    }

    private static RuleMatch? CheckCreation(BaseObjectCreationExpressionSyntax creation, SemanticModel model, CancellationToken ct)
    {
        if (creation.ArgumentList?.Arguments is not [var arg])
        {
            return null;
        }

        var type = model.GetTypeInfo(creation, ct).Type;
        var typeRef = TypeRef.From(type) ?? (creation is ObjectCreationExpressionSyntax o ? TypeRef.FromSyntax(o.Type) : null);
        if (typeRef is not { } t || !t.IsAny(RawHtmlTypes))
        {
            return null;
        }

        return GradeRawSink(creation, $"new {t.Name}", arg.Expression, model, ct);
    }

    private static RuleMatch? CheckCast(CastExpressionSyntax cast, SemanticModel model, CancellationToken ct)
    {
        var type = model.GetTypeInfo(cast.Type, ct).Type;
        var typeRef = TypeRef.From(type) ?? TypeRef.FromSyntax(cast.Type);
        if (typeRef is not { } t || !t.Is("Microsoft.AspNetCore.Components.MarkupString"))
        {
            return null;
        }

        return GradeRawSink(cast, "(MarkupString)", cast.Expression, model, ct);
    }

    private static RuleMatch? GradeRawSink(SyntaxNode node, string sink, ExpressionSyntax value, SemanticModel model, CancellationToken ct)
    {
        if (IsSafeHtmlValue(value, model, ct))
        {
            return null;
        }

        if (UnencodedHowBuilt(value, model, ct) is { } how)
        {
            return new RuleMatch(
                node,
                $"HTML passed to {sink} is built with {how} without encoding, allowing script injection (CWE-79). Let Razor encode values automatically, or encode each value with HtmlEncoder.Default.Encode.");
        }

        return new RuleMatch(
            node,
            $"{sink} renders a runtime value without HTML encoding, allowing script injection if the value is not sanitized (CWE-79). Let the view engine encode it, or sanitize the HTML against an allowlist.",
            Severity.Medium);
    }

    private static bool IsHtmlHelper(CallTarget call, InvocationExpressionSyntax invocation)
    {
        if (call.ContainingType is { IsResolved: true } resolved)
        {
            return resolved.IsAny(HtmlHelpers) || call.ReceiverTypes.Any(r => r.IsAny(HtmlHelpers));
        }

        if (call.ReceiverTypes.Any(r => r.Name is "IHtmlHelper" or "HtmlHelper"))
        {
            return true;
        }

        return invocation.Expression is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "Html" or "html" } };
    }

    private static (string, ExpressionSyntax)? HtmlContentArgument(CallTarget call, InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        var content = call.Argument(invocation.ArgumentList, "content", 0);
        var contentType = call.Argument(invocation.ArgumentList, "contentType", 1);
        if (content is null || contentType is null || !IsHtmlMimeType(contentType.Expression, model, ct))
        {
            return null;
        }

        if (call.ContainingType is { IsResolved: true } resolved)
        {
            return ContentSink(resolved) is { } sink ? (sink, content.Expression) : null;
        }

        if (invocation.Expression is MemberAccessExpressionSyntax { Expression: var receiver }
            && TypeRef.FromSyntax(receiver) is { Name: "Results" or "TypedResults" } resultsType)
        {
            return ($"{resultsType.Name}.Content", content.Expression);
        }

        if (invocation.Expression is IdentifierNameSyntax or MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax }
            && invocation.FirstAncestorOrSelf<ClassDeclarationSyntax>() is { } cls
            && WebEndpoint.IsControllerOrPageType(cls, model, ct))
        {
            return ("Content", content.Expression);
        }

        return null;
    }

    /// <summary>The sink a resolved <c>Content(…)</c> call is: <c>Results.Content</c>, <c>TypedResults.Content</c> or a controller's <c>Content</c>.</summary>
    private static string? ContentSink(TypeRef type)
    {
        if (type.Is("Microsoft.AspNetCore.Http.Results") || type.Is("Microsoft.AspNetCore.Http.TypedResults"))
        {
            return $"{type.Name}.Content";
        }

        return type.Is("Microsoft.AspNetCore.Mvc.ControllerBase") || type.Is("System.Web.Mvc.Controller") ? "Content" : null;
    }

    private static ExpressionSyntax? ResponseWriteArgument(CallTarget call, InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        if (call.ContainingType is { IsResolved: true } resolved)
        {
            if (resolved.Is("Microsoft.AspNetCore.Http.HttpResponseWritingExtensions"))
            {
                // Extension form response.WriteAsync(text) vs static HttpResponseWritingExtensions.WriteAsync(response, text).
                var isStatic = invocation.Expression is MemberAccessExpressionSyntax { Expression: var r }
                    && TypeRef.FromSyntax(r) is { Name: "HttpResponseWritingExtensions" };
                return call.Argument(invocation.ArgumentList, "text", isStatic ? 1 : 0)?.Expression;
            }

            if (resolved.Is("System.Web.HttpResponse") || resolved.Is("System.Web.HttpResponseBase"))
            {
                return call.Argument(invocation.ArgumentList, "s", 0)?.Expression;
            }

            return null;
        }

        if (invocation.Expression is MemberAccessExpressionSyntax { Expression: var target }
            && (target is IdentifierNameSyntax { Identifier.ValueText: "Response" or "response" }
                || target is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Response" }))
        {
            return invocation.ArgumentList.Arguments.FirstOrDefault()?.Expression;
        }

        return null;
    }

    private static bool IsHtmlMimeType(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        model.GetConstantValue(expression, ct) is { HasValue: true, Value: string mime }
        && (mime.StartsWith("text/html", StringComparison.OrdinalIgnoreCase)
            || mime.StartsWith("application/xhtml+xml", StringComparison.OrdinalIgnoreCase));

    private static bool ContainsHtmlTag(ExpressionSyntax expression, SemanticModel model, CancellationToken ct, int depth = 0)
    {
        if (depth > 4)
        {
            return false;
        }

        if (expression is IdentifierNameSyntax id && model.GetSymbolInfo(id, ct).Symbol is ILocalSymbol local)
        {
            return StringFlow.Assignments(local, id, model, ct).Any(v => ContainsHtmlTag(v, model, ct, depth + 1));
        }

        foreach (var node in expression.DescendantNodesAndSelf())
        {
            switch (node)
            {
                case LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.StringLiteralExpression)
                    && HtmlTagPattern().IsMatch(literal.Token.ValueText):
                    return true;
                case InterpolatedStringTextSyntax text when HtmlTagPattern().IsMatch(text.TextToken.ValueText):
                    return true;
            }
        }

        return false;
    }

    private static bool SetsHtmlContentType(SyntaxNode node)
    {
        var body = node.FirstAncestorOrSelf<SyntaxNode>(n => n is BaseMethodDeclarationSyntax or LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax);
        return body?.DescendantNodes().OfType<AssignmentExpressionSyntax>().Any(a =>
            MemberAssignment.NameOf(a.Left) == "ContentType"
            && a.Right is LiteralExpressionSyntax literal
            && literal.Token.ValueText.Contains("text/html", StringComparison.OrdinalIgnoreCase)) == true;
    }

    /// <summary>Like <see cref="StringFlow.HowBuilt"/>, but ignores parts that are HTML-encoded or non-markup primitives.</summary>
    private static string? UnencodedHowBuilt(ExpressionSyntax expression, SemanticModel model, CancellationToken ct, int depth = 0)
    {
        if (depth > 4 || IsSafeHtmlValue(expression, model, ct))
        {
            return null;
        }

        switch (expression)
        {
            case ParenthesizedExpressionSyntax p:
                return UnencodedHowBuilt(p.Expression, model, ct, depth);

            case CastExpressionSyntax c:
                return UnencodedHowBuilt(c.Expression, model, ct, depth);

            case ConditionalExpressionSyntax c:
                return UnencodedHowBuilt(c.WhenTrue, model, ct, depth + 1) ?? UnencodedHowBuilt(c.WhenFalse, model, ct, depth + 1);

            case InterpolatedStringExpressionSyntax interpolated:
                return interpolated.Contents.OfType<InterpolationSyntax>().Any(i => IsUnencodedRuntimePart(i.Expression, model, depth, ct))
                    ? "string interpolation"
                    : null;

            case BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.AddExpression):
                return IsUnencodedRuntimePart(binary.Left, model, depth, ct) || IsUnencodedRuntimePart(binary.Right, model, depth, ct)
                    ? "string concatenation"
                    : null;

            case InvocationExpressionSyntax invocation when CallTarget.Of(invocation, model, ct) is { } call:
                return UnencodedCallHowBuilt(call, invocation, model, depth, ct);

            case IdentifierNameSyntax id when model.GetSymbolInfo(id, ct).Symbol is ILocalSymbol local:
                return StringFlow.Assignments(local, id, model, ct)
                    .Select(v => UnencodedHowBuilt(v, model, ct, depth + 1))
                    .FirstOrDefault(h => h is not null);

            default:
                return null;
        }
    }

    /// <summary><c>string.Format</c>, <c>Concat</c> or <c>Join</c> with an unencoded run-time part; other calls as <see cref="StringFlow.HowBuilt"/> says.</summary>
    private static string? UnencodedCallHowBuilt(CallTarget call, InvocationExpressionSyntax invocation, SemanticModel model, int depth, CancellationToken ct)
    {
        if (call.ContainingType is { } t && t.Is("System.String") && call.Name is "Format" or "Concat" or "Join")
        {
            var values = call.Name == "Format" ? invocation.ArgumentList.Arguments.Skip(1) : invocation.ArgumentList.Arguments;
            return values.Any(a => IsUnencodedRuntimePart(a.Expression, model, depth, ct)) ? $"string.{call.Name}" : null;
        }

        // Fall back to StringFlow for StringBuilder.ToString().
        return StringFlow.HowBuilt(invocation, model, ct, depth);
    }

    private static bool IsUnencodedRuntimePart(ExpressionSyntax expression, SemanticModel model, int depth, CancellationToken ct)
    {
        if (IsSafeHtmlValue(expression, model, ct))
        {
            return false;
        }

        if (expression is IdentifierNameSyntax id && model.GetSymbolInfo(id, ct).Symbol is ILocalSymbol local && depth < 4)
        {
            var values = StringFlow.Assignments(local, id, model, ct).ToList();
            return values.Count == 0
                || values.Any(v => IsUnencodedRuntimePart(v, model, depth + 1, ct) || UnencodedHowBuilt(v, model, ct, depth + 1) is not null);
        }

        if (expression is BinaryExpressionSyntax or InterpolatedStringExpressionSyntax or ParenthesizedExpressionSyntax)
        {
            return UnencodedHowBuilt(expression, model, ct, depth + 1) is not null;
        }

        return true;
    }

    private static bool IsSafeHtmlValue(ExpressionSyntax expression, SemanticModel model, CancellationToken ct, int depth = 0)
    {
        while (expression is ParenthesizedExpressionSyntax p)
        {
            expression = p.Expression;
        }

        if (model.GetConstantValue(expression, ct).HasValue
            || expression is InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "nameof" } })
        {
            return true;
        }

        var type = model.GetTypeInfo(expression, ct).Type;
        if (type is not null && IsMarkupSafePrimitive(type))
        {
            return true;
        }

        if (expression is InvocationExpressionSyntax invocation && CallTarget.Of(invocation, model, ct) is { } call && IsEncodingCall(call, invocation))
        {
            return true;
        }

        if (depth < 4 && expression is IdentifierNameSyntax id && model.GetSymbolInfo(id, ct).Symbol is ILocalSymbol local)
        {
            var values = StringFlow.Assignments(local, id, model, ct).ToList();
            return values.Count > 0 && values.All(v => IsSafeHtmlValue(v, model, ct, depth + 1));
        }

        return false;
    }

    /// <summary><c>HttpUtility.HtmlEncode</c>, <c>JavaScriptStringEncode</c> or <c>HtmlEncoder.Encode</c>.</summary>
    private static bool IsEncodingCall(CallTarget call, InvocationExpressionSyntax invocation)
    {
        if (call.Name is "HtmlEncode" or "JavaScriptStringEncode")
        {
            return call.ContainingType is not { IsResolved: true } owner || owner.IsAny(Encoders);
        }

        return call.Name == "Encode"
            && (call.ContainingType is { IsResolved: true } enc && enc.IsAny(Encoders)
                || invocation.Expression is MemberAccessExpressionSyntax { Expression: var target }
                    && target.ToString().Contains("HtmlEncoder", StringComparison.Ordinal));
    }

    private static bool IsMarkupSafePrimitive(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var inner] })
        {
            type = inner;
        }

        return type.SpecialType is SpecialType.System_Boolean
            or SpecialType.System_Byte or SpecialType.System_SByte
            or SpecialType.System_Int16 or SpecialType.System_UInt16
            or SpecialType.System_Int32 or SpecialType.System_UInt32
            or SpecialType.System_Int64 or SpecialType.System_UInt64
            || (TypeRef.From(type) is { } t && t.Is("System.Guid"));
    }

    [GeneratedRegex(@"<[A-Za-z][A-Za-z0-9]*[\s>/]", RegexOptions.CultureInvariant)]
    private static partial Regex HtmlTagPattern();
}
