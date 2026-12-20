using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Unbounded HTTP request body or multipart size limits (CWE-770): <c>[DisableRequestSizeLimit]</c>,
/// <c>MaxRequestBodySize = null</c> (or <c>long.MaxValue</c>), <c>[RequestSizeLimit(long.MaxValue)]</c> and
/// <c>FormOptions.MultipartBodyLengthLimit = long.MaxValue</c>.
/// </summary>
[LydiusRule(
    "csharp/request-size-limit-disabled",
    FindingKind.Sast,
    "Request size limit disabled",
    Severity.Medium,
    "[DisableRequestSizeLimit], MaxRequestBodySize = null, [RequestSizeLimit(long.MaxValue)] and unbounded FormOptions.MultipartBodyLengthLimit.",
    HelpUri = "https://cwe.mitre.org/data/definitions/770.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class RequestSizeLimitDisabledRule : ICSharpRule
{
    private const long UnboundedThreshold = int.MaxValue;
    private const string DisableAttribute = "Microsoft.AspNetCore.Mvc.DisableRequestSizeLimitAttribute";
    private const string LimitAttribute = "Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute";
    private const string FormOptions = "Microsoft.AspNetCore.Http.Features.FormOptions";

    private static readonly string[] MaxRequestBodyOwners =
    [
        "Microsoft.AspNetCore.Server.Kestrel.Core.KestrelServerLimits",
        "Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature",
        "Microsoft.AspNetCore.Server.HttpSys.HttpSysOptions",
    ];

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();

            var match = node switch
            {
                AttributeSyntax attribute => CheckAttribute(attribute, model, ct),
                AssignmentExpressionSyntax => CheckAssignment(node, model, ct),
                _ => null,
            };

            if (match is not null)
            {
                yield return match;
            }
        }
    }

    private static RuleMatch? CheckAttribute(AttributeSyntax attribute, SemanticModel model, CancellationToken ct)
    {
        var written = TypeRef.FromSyntax(attribute.Name)?.Name;
        var resolved = TypeRef.From(model.GetTypeInfo(attribute, ct).Type);

        if (written is "DisableRequestSizeLimit" or "DisableRequestSizeLimitAttribute")
        {
            if (resolved is { IsResolved: true } r && !r.Is(DisableAttribute))
            {
                return null;
            }

            return new RuleMatch(
                attribute,
                "[DisableRequestSizeLimit] removes the HTTP request body size cap, allowing a single caller to exhaust memory or disk (CWE-770). Set an explicit upper bound with [RequestSizeLimit(bytes)] instead.");
        }

        if (written is "RequestSizeLimit" or "RequestSizeLimitAttribute"
            && attribute.ArgumentList?.Arguments is [var arg])
        {
            if (resolved is { IsResolved: true } r && !r.Is(LimitAttribute))
            {
                return null;
            }

            if (IsUnboundedLimit(arg.Expression, model, ct))
            {
                return new RuleMatch(
                    attribute,
                    "[RequestSizeLimit] is set to an effectively unbounded value, allowing callers to exhaust memory or disk (CWE-770). Choose a realistic maximum byte count.");
            }
        }

        return null;
    }

    private static RuleMatch? CheckAssignment(SyntaxNode node, SemanticModel model, CancellationToken ct)
    {
        if (MemberAssignment.Of(node, model, ct) is not { } assignment)
        {
            return null;
        }

        if (assignment.Name == "MaxRequestBodySize")
        {
            if (assignment.OwnerTypes.Any(t => t.IsResolved) && !assignment.OwnerTypes.Any(t => t.IsAny(MaxRequestBodyOwners)))
            {
                return null;
            }

            if (assignment.Value.IsKind(SyntaxKind.NullLiteralExpression) || IsUnboundedLimit(assignment.Value, model, ct))
            {
                return new RuleMatch(
                    node,
                    "MaxRequestBodySize is disabled or unbounded, allowing arbitrarily large request bodies that can exhaust memory or disk (CWE-770). Configure an explicit byte limit.");
            }
        }

        if (assignment.Name == "MultipartBodyLengthLimit")
        {
            if (assignment.OwnerTypes.Any(t => t.IsResolved) && !assignment.IsOn(FormOptions))
            {
                return null;
            }

            if (IsUnboundedLimit(assignment.Value, model, ct))
            {
                return new RuleMatch(
                    node,
                    "MultipartBodyLengthLimit is set to an effectively unbounded value, allowing multipart uploads to exhaust memory or disk (CWE-770). Configure an explicit byte limit.");
            }
        }

        return null;
    }

    private static bool IsUnboundedLimit(ExpressionSyntax expression, SemanticModel model, CancellationToken ct)
    {
        if (model.GetConstantValue(expression, ct) is { HasValue: true } constant)
        {
            return constant.Value switch
            {
                long l => l >= UnboundedThreshold,
                int i => i >= UnboundedThreshold,
                ulong ul => ul >= (ulong)UnboundedThreshold,
                _ => false,
            };
        }

        return expression is MemberAccessExpressionSyntax
        {
            Name.Identifier.ValueText: "MaxValue",
            Expression: PredefinedTypeSyntax { Keyword.RawKind: (int)SyntaxKind.LongKeyword or (int)SyntaxKind.IntKeyword }
                or IdentifierNameSyntax { Identifier.ValueText: "Int64" or "Int32" },
        };
    }
}
