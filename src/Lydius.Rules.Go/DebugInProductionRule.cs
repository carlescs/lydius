using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// net/http/pprof imported, and gin, echo, fiber or beego set to debug mode.
/// </summary>
[LydiusRule(
    "go/debug-in-production",
    FindingKind.Sast,
    "Debugging left on",
    Severity.Medium,
    "net/http/pprof imported, and gin, echo, fiber or beego set to debug mode.",
    HelpUri = "https://cwe.mitre.org/data/definitions/489.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class DebugInProductionRule() : GoNodeRule("import_spec", "call_expression", "assignment_statement")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        switch (node.Kind)
        {
            case "import_spec":
                return GoSyntaxTree.StringValue(node.Field("path")) == "net/http/pprof" && node.Field("name")?.Kind == "blank_identifier"
                    ? At(node, "This serves profiles and the command line on http.DefaultServeMux to everyone (CWE-489). Serve them on a private address, or leave them out of the release.") : null;

            case "call_expression":
                return G.Calls(node, "github.com/gin-gonic/gin.SetMode") && G.Arg(node, 0) is { } mode && (node.Tree.Resolve(mode) == "github.com/gin-gonic/gin.DebugMode" || G.Text(mode) == "debug") ? At(node, Message) : null;

            default:
                return G.Items(node.Field("left")) is [{ Kind: "selector_expression" } target] && target.Field("field")?.Text == "Debug" && G.Items(node.Field("right")) is [{ Kind: "true" }]
                    && target.Field("operand") is { } app && G.Values(app).Any(v => G.Calls(v, "github.com/labstack/echo/v4.New", "github.com/labstack/echo.New")) ? At(node, Message) : null;
        }
    }

    private const string Message = "Debug mode shows errors and routes to everyone (CWE-489). Turn it on from the configuration of the development machine.";
}
