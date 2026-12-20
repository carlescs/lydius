using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// LDAP connections made without authentication (CWE-521): <c>AuthenticationTypes.None</c> or
/// <c>AuthenticationTypes.Anonymous</c> given to a <c>DirectoryEntry</c>, and <c>AuthType.Anonymous</c> on an
/// <c>LdapConnection</c>. Anonymous binds let anyone query the directory, and the server cannot tell who asked.
/// </summary>
[LydiusRule(
    "csharp/unauthenticated-ldap",
    FindingKind.Sast,
    "Unauthenticated LDAP connection",
    Severity.High,
    "DirectoryEntry and LdapConnection set to bind anonymously or without authentication.",
    HelpUri = "https://cwe.mitre.org/data/definitions/521.html",
    Group = "Authentication and sessions")]
public sealed class UnauthenticatedLdapRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var access in root.DescendantNodes().OfType<MemberAccessExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            var name = access.Name.Identifier.ValueText;
            if (name is not ("None" or "Anonymous"))
            {
                continue;
            }

            var type = model.GetSymbolInfo(access, ct).Symbol is IFieldSymbol { ContainingType.TypeKind: TypeKind.Enum } field
                ? TypeRef.From(field.ContainingType)
                : TypeRef.FromSyntax(access.Expression);
            var ldap = type is { } t && (t.Is("System.DirectoryServices.AuthenticationTypes") || name == "Anonymous" && t.Is("System.DirectoryServices.Protocols.AuthType"));
            if (ldap && !IsComparison(access))
            {
                yield return new RuleMatch(
                    access,
                    $"'{type!.Value.Name}.{name}' binds to the directory without authentication, so anyone can query it and the server cannot tell who asked (CWE-521). Use Secure (with credentials) or Negotiate/Kerberos.");
            }
        }
    }

    private static bool IsComparison(SyntaxNode node) =>
        node.Parent is BinaryExpressionSyntax or ConstantPatternSyntax or CaseSwitchLabelSyntax;
}
