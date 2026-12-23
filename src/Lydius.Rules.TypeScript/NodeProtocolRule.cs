using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>import 'fs'</c>, where <c>node:fs</c> cannot be confused with a package.
/// </summary>
[LydiusRule(
    "typescript/node-protocol",
    FindingKind.Sast,
    "Node.js module without node:",
    Severity.Info,
    "import 'fs', where node:fs cannot be confused with a package.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7772",
    Group = "Node.js",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class NodeProtocolRule() : TypeScriptNodeRule("import_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("source")?.Text.Trim('\'', '"') is "assert" or "async_hooks" or "buffer" or "child_process" or "cluster" or "crypto" or "dgram" or "dns" or "events" or "fs" or "fs/promises" or "http" or "http2" or "https" or "net" or "os" or "path" or "perf_hooks" or "process" or "querystring" or "readline" or "stream" or "stream/promises" or "string_decoder" or "timers" or "timers/promises" or "tls" or "tty" or "url" or "util" or "v8" or "vm" or "worker_threads" or "zlib" ? At(node.Field("source")!, "Write node: before it, so that no package can take its place.") : null;
}
