using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Shell commands built from runtime values (see <see cref="StringFlow"/>):
/// <list type="bullet">
/// <item><c>exec</c> and <c>execSync</c> of <c>child_process</c>, which run their command through a shell;</item>
/// <item><c>spawn</c>, <c>spawnSync</c>, <c>execFile</c> and <c>execFileSync</c> with <c>shell: true</c>;</item>
/// <item><c>exec</c> of shelljs and <c>execaCommand</c>/<c>execaCommandSync</c> of execa.</item>
/// </list>
/// The functions are found through the file's imports and <c>require</c> calls, so another <c>exec</c> (a regex's,
/// a database driver's) is not reported. <c>execFile</c> and <c>spawn</c> without a shell pass each argument as-is.
/// </summary>
[LydiusRule(
    "typescript/command-injection",
    FindingKind.Sast,
    "Command injection",
    Severity.High,
    "Shell commands built from runtime values and run by child_process (exec, or spawn and execFile with shell: true), shelljs or execa.",
    HelpUri = "https://cwe.mitre.org/data/definitions/78.html",
    Group = "Injection")]
public sealed class CommandInjectionRule : ITypeScriptRule
{
    private static readonly HashSet<(string Module, string Name)> ShellCommands =
    [
        ("child_process", "exec"), ("child_process", "execSync"),
        ("shelljs", "exec"),
        ("execa", "execaCommand"), ("execa", "execaCommandSync"),
    ];

    private static readonly HashSet<string> ShellOptional = new(StringComparer.Ordinal) { "spawn", "spawnSync", "execFile", "execFileSync" };

    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var call in tree.Root.Descendants("call_expression"))
        {
            if (call.Field("function") is not { } callee || tree.Resolve(callee) is not { } target)
            {
                continue;
            }

            var arguments = StringFlow.Arguments(call);
            if (arguments.Count == 0)
            {
                continue;
            }

            var name = $"{target.Module}.{target.Name}";
            if (ShellCommands.Contains((target.Module, target.Name)) && StringFlow.HowBuilt(arguments[0]) is { } how)
            {
                yield return new TsRuleMatch(
                    call,
                    $"The shell command run by {name} is built with {how} (CWE-78): shell syntax in the value runs other commands. Use execFile or spawn without a shell, and pass each value as its own argument.");
            }
            else if (target.Module == "child_process" && ShellOptional.Contains(target.Name) && HasShellOption(arguments)
                && (StringFlow.HowBuilt(arguments[0]) ?? BuiltArgument(arguments)) is { } howShell)
            {
                yield return new TsRuleMatch(
                    call,
                    $"{name} runs with shell: true, and its command is built with {howShell} (CWE-78): shell syntax in the value runs other commands. Drop the shell option, so each argument is passed as-is.");
            }
        }
    }

    /// <summary><c>{ shell: true }</c> (or a shell's path) in the options object.</summary>
    private static bool HasShellOption(IReadOnlyList<TsNode> arguments) =>
        arguments.Any(a => a.Kind == "object" && a.NamedChildren.Any(p =>
            p.Kind == "pair" && p.Field("key")?.Text == "shell" && p.Field("value") is { } value && value.Kind != "false"));

    /// <summary>How an element of the argument array is built, when one is.</summary>
    private static string? BuiltArgument(IReadOnlyList<TsNode> arguments) =>
        arguments.Count > 1 && arguments[1].Kind == "array"
            ? arguments[1].NamedChildren.Select(e => StringFlow.HowBuilt(e)).FirstOrDefault(h => h is not null)
            : null;
}
