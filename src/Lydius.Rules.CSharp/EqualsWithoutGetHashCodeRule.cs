using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Classes and structs that override <c>Equals(object)</c> without <c>GetHashCode()</c>, or the other way round
/// (CWE-581): equal objects then get different hash codes, so dictionaries, hash sets, <c>Distinct</c> and
/// <c>GroupBy</c> treat them as different. Records generate both and are left out.
/// </summary>
[LydiusRule(
    "csharp/equals-without-gethashcode",
    FindingKind.Sast,
    "Equals without GetHashCode",
    Severity.Medium,
    "Types that override Equals(object) or GetHashCode() but not both.",
    HelpUri = "https://cwe.mitre.org/data/definitions/581.html",
    Group = "Reliability")]
public sealed class EqualsWithoutGetHashCodeRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var type in root.DescendantNodes().OfType<TypeDeclarationSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (type is not (ClassDeclarationSyntax or StructDeclarationSyntax) || model.GetDeclaredSymbol(type, ct) is not { } symbol)
            {
                continue;
            }

            // Partial types: look at every part, report on the part with the override.
            var members = symbol.GetMembers().OfType<IMethodSymbol>().Where(m => m.IsOverride).ToList();
            var equals = members.FirstOrDefault(m => m is { Name: "Equals", Parameters: [{ Type.SpecialType: SpecialType.System_Object }] });
            var hash = members.FirstOrDefault(m => m is { Name: "GetHashCode", Parameters: [] });
            if ((equals is null) == (hash is null))
            {
                continue;
            }

            var present = (equals ?? hash)!;
            if (present.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(ct) is MethodDeclarationSyntax declaration && type.Contains(declaration))
            {
                var missing = equals is null ? "Equals(object)" : "GetHashCode()";
                yield return new RuleMatch(
                    declaration,
                    $"'{symbol.Name}' overrides {present.Name} but not {missing}, so equal objects can get different hash codes and hash-based collections treat them as different (CWE-581). Override {missing} too, using the same fields.",
                    Span: declaration.Identifier.Span);
            }
        }
    }
}
