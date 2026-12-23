using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>express.static</c> registered after the session middleware: caches can keep a visitor's session cookie with a
/// public file.
/// </summary>
[LydiusRule(
    "typescript/static-files-with-session",
    FindingKind.Sast,
    "Session started before static files are served",
    Severity.Info,
    "express.static registered after the session middleware: caches can keep a visitor's session cookie with a public file.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-8441",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class StaticFilesWithSessionRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Calls.CalleeName(node) != "static" || Calls.Receiver(node)?.Text != "express" || node.Ancestors().FirstOrDefault(a => a.Kind == "expression_statement") is not { } statement || statement.Parent is not { } block)
        {
            return null;
        }

        var before = Ts.Statements(block).TakeWhile(s => !s.Equals(statement));
        return before.Any(s => s.Descendants("call_expression").Any(c => c.Field("function") is { Kind: "identifier" } f && node.Tree.Resolve(f)?.Module is "express-session" or "cookie-session"))
            ? At(node, "Public files are sent with a session cookie, which a shared cache can hand to others. Serve them before the session starts.")
            : null;
    }
}
