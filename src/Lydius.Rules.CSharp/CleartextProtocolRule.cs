using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Network connections that send data unencrypted (CWE-319): <c>http://</c>, <c>ftp://</c> and <c>telnet://</c> URLs
/// passed to <c>new Uri(…)</c>, <c>HttpClient</c> request methods or <c>WebRequest.Create</c>, and <c>EnableSsl = false</c>
/// on <c>SmtpClient</c> or <c>FtpWebRequest</c>. Anyone on the path can read or change the traffic. Local addresses
/// (<c>localhost</c>, <c>127.*</c>, <c>[::1]</c>, <c>*.localhost</c>) and documentation domains (<c>example.com</c>…) are
/// left out.
/// </summary>
[LydiusRule(
    "csharp/cleartext-protocol",
    FindingKind.Sast,
    "Clear-text protocol",
    Severity.Medium,
    "Unencrypted HTTP, FTP and Telnet URLs used for requests, and EnableSsl = false on SmtpClient and FtpWebRequest.",
    HelpUri = "https://cwe.mitre.org/data/definitions/319.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class CleartextProtocolRule : ICSharpRule
{
    private static readonly string[] LocalSuffixes = [".localhost", ".local", ".example.com", ".test", ".invalid"];

    private static readonly string[] Schemes = ["http://", "ftp://", "telnet://"];

    private static readonly HashSet<string> RequestMethods =
    [
        "GetAsync", "PostAsync", "PutAsync", "PatchAsync", "DeleteAsync", "GetStringAsync", "GetByteArrayAsync", "GetStreamAsync",
        "GetFromJsonAsync", "PostAsJsonAsync", "PutAsJsonAsync", "PatchAsJsonAsync", "DeleteFromJsonAsync", "Create", "CreateHttp",
        "DownloadString", "DownloadStringTaskAsync", "DownloadData", "DownloadDataTaskAsync", "DownloadFile", "DownloadFileTaskAsync",
        "UploadString", "UploadData", "UploadFile", "UploadStringTaskAsync", "UploadDataTaskAsync", "UploadFileTaskAsync", "OpenRead",
    ];

    private static readonly string[] Clients =
    [
        "System.Net.Http.HttpClient", "System.Net.WebRequest", "System.Net.HttpWebRequest", "System.Net.WebClient",
        "System.Net.Http.Json.HttpClientJsonExtensions",
    ];

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            switch (node)
            {
                case AssignmentExpressionSyntax assignment when MemberAssignment.Of(assignment, model, ct) is { Name: "EnableSsl" } member
                    && (member.IsOn("System.Net.Mail.SmtpClient") || member.IsOn("System.Net.FtpWebRequest"))
                    && model.GetConstantValue(assignment.Right, ct) is { HasValue: true, Value: false }:
                    yield return new RuleMatch(
                        assignment,
                        "EnableSsl = false sends mail or files, and the credentials, unencrypted, so anyone on the network can read or change them (CWE-319). Leave EnableSsl on.");
                    break;

                case ArgumentSyntax argument when UnsafeUrl(argument.Expression, model, ct) is { } url && IsRequest(argument, model, ct):
                    yield return new RuleMatch(
                        argument,
                        $"'{url}' is sent unencrypted, so anyone on the network can read or change the traffic (CWE-319). Use https:// (or ftps:// or ssh), unless this is a local address.");
                    break;
            }
        }
    }

    private static string? UnsafeUrl(ExpressionSyntax expression, SemanticModel model, CancellationToken ct)
    {
        var text = LeadingText(expression, model, ct);
        if (text is null || Schemes.FirstOrDefault(p => text.StartsWith(p, StringComparison.OrdinalIgnoreCase)) is not { } scheme)
        {
            return null;
        }

        var rest = text[scheme.Length..];
        var hostEnd = rest.IndexOfAny(['/', '?', '#']);
        var authority = hostEnd < 0 ? rest : rest[..hostEnd];
        var host = authority[(authority.LastIndexOf('@') + 1)..];
        host = host.StartsWith('[') ? host[..(host.IndexOf(']') + 1)] : host.Split(':')[0];
        return IsLocalOrExample(host.ToLowerInvariant()) ? null : text;
    }

    /// <summary>Local addresses and documentation domains, which never carry real traffic.</summary>
    private static bool IsLocalOrExample(string host) =>
        host.Length == 0 || host is "localhost" or "[::1]" or "0.0.0.0" or "+" or "*" or "example.com" or "example.org" or "example.net"
        || host.StartsWith("127.", StringComparison.Ordinal)
        || LocalSuffixes.Any(suffix => host.EndsWith(suffix, StringComparison.Ordinal));

    /// <summary>A constant string, or the text an interpolated string starts with.</summary>
    private static string? LeadingText(ExpressionSyntax expression, SemanticModel model, CancellationToken ct)
    {
        if (model.GetConstantValue(expression, ct) is { HasValue: true, Value: string constant })
        {
            return constant;
        }

        return expression is InterpolatedStringExpressionSyntax { Contents: [InterpolatedStringTextSyntax first, ..] } ? first.TextToken.ValueText : null;
    }

    private static bool IsRequest(ArgumentSyntax argument, SemanticModel model, CancellationToken ct)
    {
        switch (argument.Parent?.Parent)
        {
            case BaseObjectCreationExpressionSyntax creation:
                var type = TypeRef.From(model.GetTypeInfo(creation, ct).Type)
                    ?? (creation is ObjectCreationExpressionSyntax { Type: var written } ? TypeRef.FromSyntax(written) : null);
                return type is { } t && (t.Is("System.Uri") || t.Is("System.Net.Http.HttpRequestMessage"));

            case InvocationExpressionSyntax invocation when Expressions.NameOf(invocation.Expression) is { } name && RequestMethods.Contains(name):
                return CallTarget.Of(invocation, model, ct) is { } call
                    && (call.ContainingType?.IsAny(Clients) == true || call.ReceiverTypes.Any(r => r.IsAny(Clients)));

            default:
                return false;
        }
    }
}
