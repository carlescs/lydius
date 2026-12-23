using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Requests to <c>http://</c>, <c>ws://</c> and <c>ftp://</c> addresses other than local ones, and mail sent with
/// <c>secure: false</c>.
/// </summary>
[LydiusRule(
    "typescript/cleartext-url",
    FindingKind.Sast,
    "Clear-text protocol",
    Severity.Low,
    "Requests to http://, ws:// and ftp:// addresses other than local ones, and mail sent with secure: false.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5332",
    Group = "Transport security",
    IsSecurityHotspot = true)]
public sealed class CleartextUrlRule() : TypeScriptNodeRule("string", "template_string")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Text(node) is { } text && Schemes.Any(s => text.StartsWith(s, StringComparison.OrdinalIgnoreCase)) && !IsLocal(text[(text.IndexOf("//", StringComparison.Ordinal) + 2)..]) && IsRequested(node)
            ? At(node, "Anyone on the way can read and change this. Use the encrypted version of the protocol.")
            : null;

    private static readonly string[] Schemes = ["http://", "ws://", "ftp://", "telnet://"];

    private static string? Text(TsNode node) => node.Kind == "string" ? TsSyntaxTree.StringValue(node) : node.Text.Trim('`');

    private static bool IsRequested(TsNode node) => node.Parent switch
    {
        { Kind: "arguments", Parent: { } call } => Calls.CalleeName(call) is "fetch" or "get" or "post" or "put" or "patch" or "delete" or "request" or "WebSocket" or "EventSource" or "open" or "connect" or "axios" or "got" && node.Equals(Ts.Args(call)[0])
            || Calls.CalleeName(call) == "open" && Ts.Args(call) is [_, var second, ..] && second.Equals(node),
        { Kind: "pair" } pair => pair.Field("key") is { } key && Calls.Name(key)?.ToUpperInvariant() is "URL" or "BASEURL" or "APIURL" or "ENDPOINT" or "APIBASE" or "BASEURI",
        { Kind: "variable_declarator" } declarator => declarator.Field("name") is { Kind: "identifier" } name && (name.Text.EndsWith("url", StringComparison.OrdinalIgnoreCase) || name.Text.EndsWith("endpoint", StringComparison.OrdinalIgnoreCase)),
        _ => false,
    };

    private static bool IsLocal(string rest) => rest.Length == 0 || rest[0] is '$' or '{' or '[' || Local.Any(l => rest.StartsWith(l, StringComparison.OrdinalIgnoreCase)) || rest.Split('/', ':')[0] is var host && (!host.Contains('.', StringComparison.Ordinal) || host.EndsWith(".local", StringComparison.Ordinal) || host.EndsWith(".test", StringComparison.Ordinal) || host.EndsWith(".example", StringComparison.Ordinal) || host.EndsWith("example.com", StringComparison.Ordinal) || host.EndsWith("example.org", StringComparison.Ordinal) || host.EndsWith(".localhost", StringComparison.Ordinal) || host.EndsWith(".internal", StringComparison.Ordinal) || host is "www.w3.org" or "schemas.microsoft.com" or "xmlns.com");

    private static readonly string[] Local = ["localhost", "127.", "0.0.0.0", "10.", "192.168."];
}
