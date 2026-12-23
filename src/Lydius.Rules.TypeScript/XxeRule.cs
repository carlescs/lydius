using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>libxmljs</c> parsers with <c>noent: true</c>: documents can read files of the server and call its network.
/// </summary>
[LydiusRule(
    "typescript/xxe",
    FindingKind.Sast,
    "XML external entities",
    Severity.High,
    "libxmljs parsers with noent: true: documents can read files of the server and call its network.",
    HelpUri = "https://cwe.mitre.org/data/definitions/611.html",
    Group = "Injection")]
public sealed class XxeRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) is "parseXml" or "parseXmlString" or "parseXmlAsync" or "parse" && Ts.Args(node).Skip(1).Select(a => Ts.Option(a, "noent") ?? Ts.Option(a, "replaceEntities")).FirstOrDefault(v => v is not null) is { Kind: "true" } option
            ? At(option, "The document can include files of this server and addresses of its network (CWE-611). Leave this off.")
            : null;
}
