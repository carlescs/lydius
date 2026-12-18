using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// PBKDF2 used so it no longer slows down password guessing (CWE-916, CWE-760): a salt fixed in the source
/// (the same in every hash, so one precomputed table cracks them all), fewer than 100,000 iterations given as a
/// constant, or no iteration count at all (the <c>Rfc2898DeriveBytes</c> constructors then use 1,000). Checks
/// <c>new Rfc2898DeriveBytes(…)</c>, <c>Rfc2898DeriveBytes.Pbkdf2(…)</c> and ASP.NET Core's <c>KeyDerivation.Pbkdf2(…)</c>.
/// </summary>
[LydiusRule(
    "csharp/weak-password-hashing",
    FindingKind.Sast,
    "Weak password hashing",
    Severity.High,
    "PBKDF2 with a salt fixed in the source, under 100,000 iterations or the default iteration count.",
    HelpUri = "https://cwe.mitre.org/data/definitions/916.html",
    Group = "Cryptography")]
public sealed class WeakPasswordHashingRule : ICSharpRule
{
    private const int MinimumIterations = 100_000;

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            if (Pbkdf2Call(node, model, ct) is not ({ } method, { } arguments))
            {
                continue;
            }

            var salt = CallTarget.FindArgument(arguments, method, "salt", -1);
            var iterations = CallTarget.FindArgument(arguments, method, "iterations", -1)
                ?? CallTarget.FindArgument(arguments, method, "iterationCount", -1);

            if (salt is not null && ConstantBytes.Is(salt.Expression, model, ct))
            {
                yield return new RuleMatch(
                    salt,
                    "This salt is fixed in the source, so every password gets the same one and a single precomputed table cracks them all (CWE-760). Generate a random salt of 16 bytes or more for each password (RandomNumberGenerator.GetBytes) and store it with the hash.");
            }

            if (iterations is null && method.MethodKind == MethodKind.Constructor && salt is not null)
            {
                yield return new RuleMatch(
                    node,
                    $"Without an iteration count, Rfc2898DeriveBytes runs PBKDF2 only 1,000 times, which makes guessing passwords cheap (CWE-916). Pass at least {MinimumIterations:N0} iterations (OWASP suggests 600,000 with SHA-256) and HashAlgorithmName.SHA256.");
            }
            else if (iterations is not null && Expressions.IntegerConstant(iterations.Expression, model, ct) is { } count && count < MinimumIterations)
            {
                yield return new RuleMatch(
                    iterations,
                    $"{count:N0} PBKDF2 iterations make guessing passwords cheap (CWE-916). Use at least {MinimumIterations:N0} (OWASP suggests 600,000 with SHA-256).");
            }
        }
    }

    private static (IMethodSymbol? Method, ArgumentListSyntax? Arguments) Pbkdf2Call(SyntaxNode node, SemanticModel model, CancellationToken ct)
    {
        var arguments = node switch
        {
            BaseObjectCreationExpressionSyntax creation => creation.ArgumentList,
            InvocationExpressionSyntax invocation when Expressions.NameOf(invocation.Expression) == "Pbkdf2" => invocation.ArgumentList,
            _ => null,
        };
        if (arguments is null || model.GetSymbolInfo(node, ct).Symbol is not IMethodSymbol method)
        {
            return default;
        }

        var type = TypeRef.From(method.ContainingType);
        return type is { } t && (t.Is("System.Security.Cryptography.Rfc2898DeriveBytes") || t.Is("Microsoft.AspNetCore.Cryptography.KeyDerivation.KeyDerivation"))
            ? (method, arguments)
            : default;
    }
}
