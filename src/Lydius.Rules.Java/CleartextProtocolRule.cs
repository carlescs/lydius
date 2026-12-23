using System.Text.RegularExpressions;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Constant <c>http://</c>, <c>ftp://</c> and <c>telnet://</c> addresses of other machines, and <c>FTPClient</c>,
/// <c>TelnetClient</c> and <c>SMTPClient</c> of Apache Commons Net.
/// </summary>
[LydiusRule(
    "java/cleartext-protocol",
    FindingKind.Sast,
    "Unencrypted connection",
    Severity.Medium,
    "Constant http://, ftp:// and telnet:// addresses of other machines, and FTPClient, TelnetClient and SMTPClient of Apache Commons Net.",
    HelpUri = "https://cwe.mitre.org/data/definitions/319.html",
    Group = "Transport security",
    IsSecurityHotspot = true)]
public sealed class CleartextProtocolRule() : JavaNodeRule("string_literal", "object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "object_creation_expression")
        {
            return node.Tree.IsAnyType(node.Field("type"), "org.apache.commons.net.ftp.FTPClient", "org.apache.commons.net.telnet.TelnetClient", "org.apache.commons.net.smtp.SMTPClient") ? At(node, "Everyone on the network can read this (CWE-319). Use FTPSClient, SSH or SMTPSClient.") : null;
        }

        if (J.Text(node) is not { } text || Regex.Match(text, @"^(?:http|ftp|telnet)://([^/:?#\s]+)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1)) is not { Success: true } match)
        {
            return null;
        }

        var host = match.Groups[1].Value;
        var isUsed = J.Outer(node) is { Kind: "argument_list" } arguments && arguments.Parent is { } user && (user.Kind == "object_creation_expression" ? J.Simple(user.Field("type")) is "URL" or "URI" or "HttpGet" or "HttpPost" or "HttpPut" or "HttpDelete" : J.Name(user) is "create" or "openConnection" or "url" or "baseUrl" or "getForObject" or "postForObject" or "getForEntity" or "postForEntity" or "exchange" or "target" or "uri");
        return isUsed && !host.StartsWith("localhost", StringComparison.OrdinalIgnoreCase) && !host.StartsWith("127.", StringComparison.Ordinal) && !host.EndsWith(".local", StringComparison.OrdinalIgnoreCase) && !host.Contains("example.", StringComparison.OrdinalIgnoreCase) && host.Contains('.', StringComparison.Ordinal) && !J.HasTests(node.Tree)
            ? At(node, "Everyone on the network can read and change this (CWE-319). Use https.") : null;
    }
}
