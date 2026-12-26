using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// encoding/gob reading a request: the package is not hardened against data that an attacker writes.
/// </summary>
[LydiusRule(
    "go/unsafe-deserialization",
    FindingKind.Sast,
    "Go values decoded from a request",
    Severity.Medium,
    "encoding/gob reading a request: the package is not hardened against data that an attacker writes.",
    HelpUri = "https://cwe.mitre.org/data/definitions/502.html",
    Group = "Deserialization")]
public sealed class UnsafeDeserializationRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node) =>
        G.Calls(node, "encoding/gob.NewDecoder") && RequestData.IsIn(G.Arg(node, 0))
            ? At(node, "encoding/gob is not made for data of others: a small message can use up the memory (CWE-502). Use encoding/json with http.MaxBytesReader.") : null;
}
