using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>TokenValidationParameters</c> that let forged or stale JWTs through: <c>RequireSignedTokens = false</c>
/// and a <c>SignatureValidator</c> that only parses the token (High); <c>ValidateLifetime = false</c> and
/// <c>RequireExpirationTime = false</c> (Medium). <c>ValidateIssuer</c> and <c>ValidateAudience</c> are left
/// alone: turning them off is common and safe with a key of one's own.
/// </summary>
[LydiusRule(
    "csharp/jwt-validation-disabled",
    FindingKind.Sast,
    "JWT validation disabled",
    Severity.High,
    "TokenValidationParameters that accept unsigned tokens or skip the signature, or expired tokens (Medium).",
    HelpUri = "https://cwe.mitre.org/data/definitions/347.html",
    Group = "Authentication and sessions")]
public sealed class JwtValidationRule : ICSharpRule
{
    private const string Parameters = "Microsoft.IdentityModel.Tokens.TokenValidationParameters";

    private static readonly HashSet<string> TokenTypes = new(StringComparer.Ordinal) { "JwtSecurityToken", "JsonWebToken" };

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes().OfType<AssignmentExpressionSyntax>())
        {
            if (MemberAssignment.Of(node, model, ct) is not { } assignment || !assignment.IsOn(Parameters))
            {
                continue;
            }

            var match = assignment.Name switch
            {
                "RequireSignedTokens" when MemberAssignment.IsFalse(assignment.Value, model, ct) => new RuleMatch(
                    node,
                    "RequireSignedTokens = false accepts unsigned JWTs, so anyone can write their own claims (CWE-347). Leave it true."),
                "SignatureValidator" when OnlyParses(assignment.Value) => new RuleMatch(
                    node,
                    "This SignatureValidator returns the token without checking its signature, so anyone can write their own claims (CWE-347). Remove it and set IssuerSigningKey."),
                "ValidateLifetime" or "RequireExpirationTime" when MemberAssignment.IsFalse(assignment.Value, model, ct) => new RuleMatch(
                    node,
                    $"{assignment.Name} = false accepts expired JWTs or JWTs without an expiry, so a leaked token works forever (CWE-613). Leave it true.",
                    Severity.Medium),
                _ => null,
            };

            if (match is not null)
            {
                yield return match;
            }
        }
    }

    /// <summary><c>(token, _) =&gt; new JwtSecurityToken(token)</c>: a validator that builds the token and checks nothing.</summary>
    private static bool OnlyParses(ExpressionSyntax value)
    {
        var body = value switch
        {
            LambdaExpressionSyntax { ExpressionBody: { } e } => e,
            LambdaExpressionSyntax { Block.Statements: [ReturnStatementSyntax { Expression: { } e }] } => e,
            _ => null,
        };
        return body is ObjectCreationExpressionSyntax { Type: var type } && TypeRef.FromSyntax(type) is { } written && TokenTypes.Contains(written.Name);
    }
}
