using System.Text.RegularExpressions;
using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Text from the request written to a log of lines with log or logrus, where a line break forges an entry.
/// </summary>
[LydiusRule(
    "go/log-injection",
    FindingKind.Sast,
    "Request text in the log",
    Severity.Low,
    "Text from the request written to a log of lines with log or logrus, where a line break forges an entry.",
    HelpUri = "https://cwe.mitre.org/data/definitions/117.html",
    Group = "Injection")]
public sealed partial class LogInjectionRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (G.Called(node) is not { } called || !called.StartsWith("log.", StringComparison.Ordinal) && !called.StartsWith("github.com/sirupsen/logrus.", StringComparison.Ordinal) || !Method().IsMatch(G.Name(node)))
        {
            return null;
        }

        var arguments = G.Args(node);
        var quoted = arguments.Select(a => G.Text(a)).FirstOrDefault(t => t is not null)?.Contains("%q", StringComparison.Ordinal) == true;
        return !quoted && arguments.FirstOrDefault(a => RequestData.IsIn(a) && a.Field("field")?.Text != "URL") is { } value && !RequestData.IsChecked(node, value)
            ? At(node, "A line break in the value forges an entry (CWE-117). Write it with %q, or use log/slog.") : null;
    }

    [GeneratedRegex("^(?:Print|Fatal|Panic|Info|Warn|Warning|Error|Debug|Trace)(?:f|ln)?$", RegexOptions.CultureInvariant)]
    private static partial Regex Method();
}
