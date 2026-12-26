using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// XPath expressions built from values that are not constants, given to antchfx's xpath, xmlquery or htmlquery.
/// </summary>
[LydiusRule(
    "go/xpath-injection",
    FindingKind.Sast,
    "XPath injection",
    Severity.High,
    "XPath expressions built from values that are not constants, given to antchfx's xpath, xmlquery or htmlquery.",
    HelpUri = "https://cwe.mitre.org/data/definitions/643.html",
    Group = "Injection")]
public sealed class XpathInjectionRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node) =>
        G.Called(node) is { } called && Path(node, called) is { } path && (Strings.HowBuilt(path) is not null || RequestData.IsIn(path))
            ? At(node, "The value can change the query (CWE-643). Compile a constant expression, and compare the value in Go.") : null;

    private static GoNode? Path(GoNode call, string called)
    {
        if (called is "github.com/antchfx/xpath.Compile" or "github.com/antchfx/xpath.MustCompile" or "github.com/antchfx/xpath.CompileWithNS")
        {
            return G.Arg(call, 0);
        }

        return called.StartsWith("github.com/antchfx/xmlquery.", StringComparison.Ordinal) || called.StartsWith("github.com/antchfx/htmlquery.", StringComparison.Ordinal)
            ? G.Name(call) switch { "Find" or "FindOne" or "FindEach" or "Query" or "QueryAll" => G.Arg(call, 1), _ => null } : null;
    }
}
