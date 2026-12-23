using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>chmod</c>, <c>mkdir</c> and <c>writeFile</c> with a mode that lets every user of the machine read and write,
/// such as <c>0o777</c>.
/// </summary>
[LydiusRule(
    "typescript/world-accessible-file",
    FindingKind.Sast,
    "File that everyone can write",
    Severity.Medium,
    "chmod, mkdir and writeFile with a mode that lets every user of the machine read and write, such as 0o777.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2612",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class WorldAccessibleFileRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) is "chmod" or "chmodSync" or "fchmod" or "fchmodSync" or "lchmod" or "mkdir" or "mkdirSync" or "writeFile" or "writeFileSync"
            && Ts.Args(node).Skip(1).Select(a => Mode(node, a)).FirstOrDefault(m => m is not null && IsOpen(m)) is { } mode
            ? At(mode, "Every user of the machine can change this file. Give rights to the owner only: 0o600, or 0o700 for folders.")
            : null;

    private static bool IsOpen(TsNode mode) => mode.Kind is "number" or "string" && mode.Text.Trim('\'', '"') is var text && Octal(mode, text) is { Length: 3 or 4 } octal
        && octal.All(c => c is >= '0' and <= '7') && (octal[^1] - '0' & 2) != 0;

    private static TsNode? Mode(TsNode call, TsNode argument)
    {
        if (argument.Kind == "object")
        {
            return Ts.Option(argument, "mode");
        }

        return Calls.CalleeName(call)!.StartsWith("write", StringComparison.Ordinal) ? null : argument;
    }

    private static string? Octal(TsNode mode, string text)
    {
        if (mode.Kind == "string")
        {
            return text;
        }

        return text.StartsWith("0o", StringComparison.OrdinalIgnoreCase) ? text[2..] : null;
    }
}
