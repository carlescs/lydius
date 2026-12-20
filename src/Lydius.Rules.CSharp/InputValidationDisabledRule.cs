using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Built-in request or model input validation switched off (CWE-20):
/// <c>ApiBehaviorOptions.SuppressModelStateInvalidFilter = true</c>,
/// <c>MvcOptions.ModelValidatorProviders.Clear()</c>, <c>[ValidateInput(false)]</c> and <c>[AllowHtml]</c>.
/// </summary>
[LydiusRule(
    "csharp/input-validation-disabled",
    FindingKind.Sast,
    "Input validation disabled",
    Severity.Medium,
    "SuppressModelStateInvalidFilter = true, ModelValidatorProviders.Clear(), [ValidateInput(false)] and [AllowHtml].",
    HelpUri = "https://cwe.mitre.org/data/definitions/20.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class InputValidationDisabledRule : ICSharpRule
{
    private const string ApiBehaviorOptions = "Microsoft.AspNetCore.Mvc.ApiBehaviorOptions";
    private const string MvcOptions = "Microsoft.AspNetCore.Mvc.MvcOptions";
    private const string ValidateInputAttribute = "System.Web.Mvc.ValidateInputAttribute";
    private const string AllowHtmlAttribute = "System.Web.Mvc.AllowHtmlAttribute";

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();

            var match = node switch
            {
                AssignmentExpressionSyntax => CheckAssignment(node, model, ct),
                InvocationExpressionSyntax invocation => CheckClearValidators(invocation, model, ct),
                AttributeSyntax attribute => CheckAttribute(attribute, model, ct),
                _ => null,
            };

            if (match is not null)
            {
                yield return match;
            }
        }
    }

    private static RuleMatch? CheckAssignment(SyntaxNode node, SemanticModel model, CancellationToken ct)
    {
        if (MemberAssignment.Of(node, model, ct) is not { Name: "SuppressModelStateInvalidFilter" } assignment
            || !IsTrue(assignment.Value, model, ct))
        {
            return null;
        }

        if (assignment.OwnerTypes.Any(t => t.IsResolved) && !assignment.IsOn(ApiBehaviorOptions))
        {
            return null;
        }

        return new RuleMatch(
            node,
            "SuppressModelStateInvalidFilter = true turns off automatic ModelState validation responses on [ApiController] actions, letting invalid payloads reach handlers that forget to check ModelState.IsValid (CWE-20). Keep the automatic filter enabled or customize InvalidModelStateResponseFactory instead.");
    }

    private static RuleMatch? CheckClearValidators(InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        if (invocation.ArgumentList.Arguments.Count != 0
            || invocation.Expression is not MemberAccessExpressionSyntax
            {
                Name.Identifier.ValueText: "Clear",
                Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ModelValidatorProviders" } providers,
            })
        {
            return null;
        }

        var owner = model.GetSymbolInfo(providers, ct).Symbol?.ContainingType;
        if (TypeRef.From(owner) is { IsResolved: true } resolved && !resolved.Is(MvcOptions))
        {
            return null;
        }

        return new RuleMatch(
            invocation,
            "ModelValidatorProviders.Clear() disables MVC model validation across all controllers (CWE-20). Keep model validators enabled.");
    }

    private static RuleMatch? CheckAttribute(AttributeSyntax attribute, SemanticModel model, CancellationToken ct)
    {
        var written = TypeRef.FromSyntax(attribute.Name)?.Name;
        var resolved = TypeRef.From(model.GetTypeInfo(attribute, ct).Type);

        if (written is "ValidateInput" or "ValidateInputAttribute")
        {
            if (resolved is { IsResolved: true } r && !r.Is(ValidateInputAttribute))
            {
                return null;
            }

            if (attribute.ArgumentList?.Arguments is [var first, ..] && MemberAssignment.IsFalse(first.Expression, model, ct))
            {
                return new RuleMatch(
                    attribute,
                    "[ValidateInput(false)] disables ASP.NET request validation for this action or controller (CWE-20). Validate and encode untrusted fields explicitly instead of disabling request validation.");
            }
        }

        if (written is "AllowHtml" or "AllowHtmlAttribute")
        {
            if (resolved is { IsResolved: true } r && !r.Is(AllowHtmlAttribute))
            {
                return null;
            }

            if (attribute.Parent?.Parent is PropertyDeclarationSyntax)
            {
                return new RuleMatch(
                    attribute,
                    "[AllowHtml] bypasses ASP.NET request validation for this property (CWE-20). Sanitize any HTML against an allowlist before storing or rendering it.");
            }
        }

        return null;
    }

    private static bool IsTrue(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        model.GetConstantValue(expression, ct) is { HasValue: true, Value: true }
        || expression.IsKind(SyntaxKind.TrueLiteralExpression);
}
