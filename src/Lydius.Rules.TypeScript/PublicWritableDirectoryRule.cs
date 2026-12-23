using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Paths under <c>/tmp</c>, <c>/var/tmp</c> or <c>/dev/shm</c> in calls that write: other users of the machine can
/// put a link or a file there first.
/// </summary>
[LydiusRule(
    "typescript/public-writable-directory",
    FindingKind.Sast,
    "File in a folder everyone can write",
    Severity.Low,
    "Paths under /tmp, /var/tmp or /dev/shm in calls that write: other users of the machine can put a link or a file there first.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5443",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class PublicWritableDirectoryRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) is "writeFile" or "writeFileSync" or "createWriteStream" or "open" or "openSync" or "appendFile" or "appendFileSync" or "mkdir" or "mkdirSync" && Ts.Args(node) is [var path, ..] && (TsSyntaxTree.StringValue(path) ?? path.Text.TrimStart('`')) is { } text
            // lydius:allow csharp/public-writable-directory: the folders this rule looks for; nothing is written there.
            && (text.StartsWith("/tmp/", StringComparison.Ordinal) || text.StartsWith("/var/tmp/", StringComparison.Ordinal) || text.StartsWith("/dev/shm/", StringComparison.Ordinal))
            ? At(path, "Other users can put a file or link there first. Create a folder of your own with fs.mkdtemp.")
            : null;
}
