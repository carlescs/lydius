using System.Text.RegularExpressions;
using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>System.Random</c> producing a secret: its <c>Next*</c>, <c>GetItems</c> or <c>Shuffle</c> result lands in
/// a variable, field, property or return value named like a token, password, salt, nonce, OTP or key, or the
/// call sits in a member named that way (<c>GenerateResetToken()</c>). Random is fine for games, sampling and
/// jitter, so other uses are not reported.
/// </summary>
[LydiusRule(
    "csharp/insecure-random",
    FindingKind.Sast,
    "Insecure randomness",
    Severity.Medium,
    "System.Random used to make tokens, passwords, keys, salts or codes.",
    HelpUri = "https://cwe.mitre.org/data/definitions/338.html")]
public sealed partial class InsecureRandomRule : ICSharpRule
{
    private static readonly HashSet<string> RandomMethods = new(StringComparer.Ordinal)
    {
        "Next", "NextBytes", "NextInt64", "NextDouble", "NextSingle", "GetItems", "GetString", "GetHexString", "Shuffle",
    };

    /// <summary>A word that names a secret on its own.</summary>
    private static readonly HashSet<string> SecretWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "token", "tokens", "password", "passwords", "passwd", "pwd", "passphrase", "passcode", "secret", "secrets", "salt", "nonce",
        "otp", "totp", "hotp", "csrf", "xsrf", "apikey", "iv",
    };

    /// <summary>Words that name a secret next to another word: an api key, a reset code, a session id.</summary>
    private static readonly Dictionary<string, string[]> QualifiedWords = new(StringComparer.OrdinalIgnoreCase)
    {
        ["key"] = ["api", "secret", "private", "encryption", "signing", "access", "aes", "hmac", "crypto"],
        ["code"] = ["verification", "verify", "reset", "confirmation", "confirm", "activation", "auth", "login", "recovery", "security", "pin", "mfa", "invite"],
        ["id"] = ["session"],
        ["pin"] = [string.Empty],
    };

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            if (CallTarget.Of(invocation, model, ct) is not { } call || !RandomMethods.Contains(call.Name)
                || !(call.ContainingType is { } type && type.Is("System.Random") || call.ReceiverTypes.Any(t => t.Is("System.Random"))))
            {
                continue;
            }

            if (TargetName(invocation) is { } target && IsSecretName(target) || EnclosingMemberName(invocation) is { } member && IsSecretName(member))
            {
                yield return new RuleMatch(
                    invocation,
                    "System.Random is predictable: its output can be guessed from a few values, so it must not make tokens, passwords, keys or salts (CWE-338). Use RandomNumberGenerator.");
            }
        }
    }

    /// <summary>Where the value goes: the variable, field or property it initializes or is assigned to.</summary>
    private static string? TargetName(SyntaxNode node)
    {
        for (var current = node.Parent; current is not null; current = current.Parent)
        {
            switch (current)
            {
                case VariableDeclaratorSyntax declarator:
                    return declarator.Identifier.ValueText;
                case PropertyDeclarationSyntax property:
                    return property.Identifier.ValueText;
                case AssignmentExpressionSyntax assignment:
                    return MemberAssignment.NameOf(assignment.Left);
                case StatementSyntax or MemberDeclarationSyntax:
                    return null;
            }
        }

        return null;
    }

    /// <summary>The member (or local function) the call is in; a return value is named by it.</summary>
    private static string? EnclosingMemberName(SyntaxNode node) =>
        node.FirstAncestorOrSelf<SyntaxNode>(n => n is MemberDeclarationSyntax or LocalFunctionStatementSyntax) switch
        {
            MethodDeclarationSyntax m => m.Identifier.ValueText,
            LocalFunctionStatementSyntax f => f.Identifier.ValueText,
            PropertyDeclarationSyntax p => p.Identifier.ValueText,
            _ => null,
        };

    internal static bool IsSecretName(string name)
    {
        var words = Words(name);
        for (var i = 0; i < words.Count; i++)
        {
            if (SecretWords.Contains(words[i]))
            {
                return true;
            }

            if (QualifiedWords.TryGetValue(words[i], out var qualifiers)
                && (qualifiers.Contains(string.Empty) || (i > 0 && qualifiers.Contains(words[i - 1], StringComparer.OrdinalIgnoreCase))))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary><c>GenerateApiKey</c> → Generate, Api, Key; <c>reset_code</c> → reset, code; <c>CSRFToken</c> → CSRF, Token.</summary>
    private static List<string> Words(string name) => [.. WordPattern().Matches(name).Select(m => m.Value)];

    [GeneratedRegex("[A-Z]+(?![a-z])|[A-Z]?[a-z]+|[0-9]+")]
    private static partial Regex WordPattern();
}
