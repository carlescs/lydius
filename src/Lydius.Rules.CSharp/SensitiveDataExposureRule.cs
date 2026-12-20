using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Exposure of sensitive diagnostic or parameter information (CWE-200):
/// <c>UseDeveloperExceptionPage()</c>, <c>DbContextOptionsBuilder.EnableSensitiveDataLogging()</c>,
/// <c>HubOptions.EnableDetailedErrors = true</c> and <c>CircuitOptions.DetailedErrors = true</c> enabled
/// unconditionally (outside an <c>IsDevelopment()</c> / <c>IsEnvironment(…)</c> / <c>Debugger.IsAttached</c> check).
/// </summary>
[LydiusRule(
    "csharp/sensitive-data-exposure",
    FindingKind.Sast,
    "Sensitive data exposure",
    Severity.Medium,
    "UseDeveloperExceptionPage(), EnableSensitiveDataLogging(), HubOptions.EnableDetailedErrors and CircuitOptions.DetailedErrors turned on outside a development environment check.",
    HelpUri = "https://cwe.mitre.org/data/definitions/200.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class SensitiveDataExposureRule : ICSharpRule
{
    private const string DeveloperPageExtensions = "Microsoft.AspNetCore.Builder.DeveloperExceptionPageExtensions";
    private const string DbContextOptionsBuilder = "Microsoft.EntityFrameworkCore.DbContextOptionsBuilder";
    private const string HubOptions = "Microsoft.AspNetCore.SignalR.HubOptions";
    private const string CircuitOptions = "Microsoft.AspNetCore.Components.Server.CircuitOptions";

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();

            if (WebEndpoint.IsInDevelopmentCheck(node))
            {
                continue;
            }

            var match = node switch
            {
                InvocationExpressionSyntax invocation => CheckInvocation(invocation, model, ct),
                AssignmentExpressionSyntax => CheckAssignment(node, model, ct),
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
        if (invocation.Expression is not MemberAccessExpressionSyntax
            || CallTarget.Of(invocation, model, ct) is not { } call)
        {
            return null;
        }

        if (call.Name == "UseDeveloperExceptionPage"
            && (call.ContainingType is not { IsResolved: true } devType || devType.Is(DeveloperPageExtensions)))
        {
            return new RuleMatch(
                invocation,
                "UseDeveloperExceptionPage is enabled outside a development environment check, exposing stack traces, request headers and source snippets to callers in production (CWE-200). Guard it with app.Environment.IsDevelopment().");
        }

        if (call.Name == "EnableSensitiveDataLogging"
            && (call.ContainingType is not { IsResolved: true } efType || efType.Is(DbContextOptionsBuilder) || call.ReceiverTypes.Any(r => r.Is(DbContextOptionsBuilder))))
        {
            // EnableSensitiveDataLogging() defaults to true; EnableSensitiveDataLogging(env.IsDevelopment()) or (false) is safe.
            var enabled = invocation.ArgumentList.Arguments.Count == 0
                || (invocation.ArgumentList.Arguments is [var arg] && IsConstantTrue(arg.Expression, model, ct));
            if (enabled)
            {
                return new RuleMatch(
                    invocation,
                    "EnableSensitiveDataLogging writes SQL parameter values (including credentials, tokens and personal data) to logs and exception messages unconditionally (CWE-200). Enable it only in development.");
            }
        }

        return null;
    }

    private static RuleMatch? CheckAssignment(SyntaxNode node, SemanticModel model, CancellationToken ct)
    {
        if (MemberAssignment.Of(node, model, ct) is not { } assignment || !IsConstantTrue(assignment.Value, model, ct))
        {
            return null;
        }

        if (assignment.Name == "EnableDetailedErrors"
            && (!assignment.OwnerTypes.Any(t => t.IsResolved) || assignment.IsOn(HubOptions)))
        {
            return new RuleMatch(
                node,
                "EnableDetailedErrors = true sends full server exception details to SignalR clients unconditionally (CWE-200). Enable it only in development.");
        }

        if (assignment.Name == "DetailedErrors"
            && (assignment.IsOn(CircuitOptions)
                || (!assignment.OwnerTypes.Any(t => t.IsResolved)
                    && assignment.OwnerTypes.Any(t => t.Name == "CircuitOptions"))))
        {
            return new RuleMatch(
                node,
                "DetailedErrors = true sends full server exception details to Blazor clients unconditionally (CWE-200). Enable it only in development.");
        }

        return null;
    }

    private static bool IsConstantTrue(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        model.GetConstantValue(expression, ct) is { HasValue: true, Value: true }
        || expression.IsKind(SyntaxKind.TrueLiteralExpression);
}
