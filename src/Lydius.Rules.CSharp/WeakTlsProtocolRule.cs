using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// SSL 2.0, SSL 3.0, TLS 1.0 and TLS 1.1 chosen in code (<c>SslProtocols.Tls11</c>, <c>SecurityProtocolType.Ssl3</c>,
/// <c>SslProtocols.Default</c>): these versions have known attacks (POODLE, BEAST) and are deprecated (CWE-327). Use
/// <c>SslProtocols.None</c>, which lets the operating system pick, or TLS 1.2 and 1.3.
/// </summary>
[LydiusRule(
    "csharp/weak-tls-protocol",
    FindingKind.Sast,
    "Weak TLS protocol",
    Severity.High,
    "SslProtocols and SecurityProtocolType values for SSL 2/3 and TLS 1.0/1.1.",
    HelpUri = "https://cwe.mitre.org/data/definitions/327.html",
    Group = "Cryptography")]
public sealed class WeakTlsProtocolRule : ICSharpRule
{
    private static readonly HashSet<string> Weak = ["Ssl2", "Ssl3", "Tls", "Tls11", "Default"];

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var access in root.DescendantNodes().OfType<MemberAccessExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            var name = access.Name.Identifier.ValueText;
            if (!Weak.Contains(name))
            {
                continue;
            }

            var enumType = model.GetSymbolInfo(access, ct).Symbol is IFieldSymbol { ContainingType: { TypeKind: TypeKind.Enum } type }
                ? TypeRef.From(type)
                : TypeRef.FromSyntax(access.Expression);
            if (enumType is { } t && (t.Is("System.Security.Authentication.SslProtocols") || t.Is("System.Net.SecurityProtocolType")))
            {
                yield return new RuleMatch(
                    access,
                    $"'{t.Name}.{name}' allows {Describe(name)}, which have known attacks and are deprecated (CWE-327). Use SslProtocols.None to let the operating system choose, or Tls12 | Tls13.");
            }
        }
    }

    private static string Describe(string name) => name switch
    {
        "Ssl2" => "SSL 2.0",
        "Ssl3" => "SSL 3.0",
        "Tls" => "TLS 1.0",
        "Tls11" => "TLS 1.1",
        _ => "SSL 3.0 and TLS 1.0",
    };
}
