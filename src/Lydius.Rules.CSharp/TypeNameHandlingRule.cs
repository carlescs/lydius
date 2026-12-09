using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// JSON deserialization that lets the payload choose the types to create (CWE-502): Json.NET's
/// <c>TypeNameHandling</c> set to anything but <c>None</c>, and <c>JavaScriptSerializer</c> built with a
/// <c>SimpleTypeResolver</c>. A <c>$type</c> in the JSON then names a gadget type whose setters run code. Settings that
/// also set a <c>SerializationBinder</c> (or the older <c>Binder</c>) in the same initializer or member are not
/// reported: a binder that allows only known types is the documented mitigation.
/// </summary>
[LydiusRule(
    "csharp/type-name-handling",
    FindingKind.Sast,
    "Insecure JSON type handling",
    Severity.High,
    "Json.NET TypeNameHandling other than None without a SerializationBinder, and JavaScriptSerializer with a SimpleTypeResolver.",
    HelpUri = "https://cwe.mitre.org/data/definitions/502.html",
    Group = "Deserialization")]
public sealed class TypeNameHandlingRule : ICSharpRule
{
    private const string TypeNameHandling = "Newtonsoft.Json.TypeNameHandling";

    private static readonly string[] UnsafeValues = ["All", "Objects", "Arrays", "Auto"];

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            if (node is AssignmentExpressionSyntax && MemberAssignment.Of(node, model, ct) is { Name: "TypeNameHandling" } assignment
                && UnsafeValues.FirstOrDefault(v => MemberAssignment.IsEnumMember(assignment.Value, TypeNameHandling, v, model, ct)) is { } value
                && !HasBinder(assignment))
            {
                yield return new RuleMatch(
                    assignment.Node,
                    $"TypeNameHandling.{value} lets the JSON name the .NET types to create ($type), which can run arbitrary code when the input is not trusted (CWE-502). Use TypeNameHandling.None, or set a SerializationBinder that allows only known types.");
            }
            else if (node is BaseObjectCreationExpressionSyntax { ArgumentList.Arguments: [var resolver, ..] } creation && IsJavaScriptSerializer(creation, model, ct)
                && resolver.Expression is BaseObjectCreationExpressionSyntax resolverCreation && TypeName(resolverCreation, model, ct) == "SimpleTypeResolver")
            {
                yield return new RuleMatch(
                    creation,
                    "JavaScriptSerializer with a SimpleTypeResolver creates the types the JSON names (__type), which can run arbitrary code (CWE-502). Drop the resolver, or use System.Text.Json.");
            }
        }
    }

    /// <summary>A <c>SerializationBinder</c> or <c>Binder</c> set anywhere in the same member (its initializers included).</summary>
    private static bool HasBinder(MemberAssignment assignment)
    {
        var scope = (SyntaxNode?)assignment.Node.FirstAncestorOrSelf<MemberDeclarationSyntax>() ?? assignment.Node.Parent;
        return scope is not null && scope.DescendantNodes().OfType<AssignmentExpressionSyntax>()
            .Any(a => MemberAssignment.NameOf(a.Left) is "SerializationBinder" or "Binder");
    }

    private static bool IsJavaScriptSerializer(BaseObjectCreationExpressionSyntax creation, SemanticModel model, CancellationToken ct) =>
        TypeName(creation, model, ct) == "JavaScriptSerializer";

    private static string? TypeName(BaseObjectCreationExpressionSyntax creation, SemanticModel model, CancellationToken ct) =>
        (TypeRef.From(model.GetTypeInfo(creation, ct).Type) ?? (creation is ObjectCreationExpressionSyntax o ? TypeRef.FromSyntax(o.Type) : null))?.Name;
}
