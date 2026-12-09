using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Code compiled from strings that are not fixed in the source:
/// <list type="bullet">
/// <item><c>eval(x)</c> and <c>new Function(…, x)</c> with any argument that is not a constant;</item>
/// <item><c>setTimeout</c>, <c>setInterval</c> and <c>setImmediate</c> given a string built at run time (a function is fine);</item>
/// <item>Node's <c>vm</c> module: <c>runInThisContext</c>, <c>runInNewContext</c>, <c>runInContext</c>, <c>compileFunction</c> and <c>new vm.Script</c>.</item>
/// </list>
/// </summary>
[LydiusRule(
    "typescript/code-injection",
    FindingKind.Sast,
    "Code injection",
    Severity.High,
    "eval, new Function, string timers and Node's vm module running code that is not a constant.",
    HelpUri = "https://cwe.mitre.org/data/definitions/95.html",
    Group = "Injection")]
public sealed class CodeInjectionRule : ITypeScriptRule
{
    private static readonly HashSet<string> Timers = new(StringComparer.Ordinal) { "setTimeout", "setInterval", "setImmediate" };

    private static readonly HashSet<string> VmFunctions = new(StringComparer.Ordinal)
    {
        "runInThisContext", "runInNewContext", "runInContext", "compileFunction", "Script",
    };

    private static readonly HashSet<string> Globals = new(StringComparer.Ordinal) { "window", "globalThis", "self", "global" };

    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var node in tree.Root.Descendants())
        {
            if (node.Kind is not ("call_expression" or "new_expression"))
            {
                continue;
            }

            var callee = node.Field(node.Kind == "call_expression" ? "function" : "constructor");
            if (callee is null)
            {
                continue;
            }

            var arguments = StringFlow.Arguments(node);
            var message = GlobalName(callee) is { } name
                ? Evaluated(name, arguments) ?? Timer(name, arguments)
                : null;
            message ??= Vm(tree, callee, arguments);
            if (message is not null)
            {
                yield return new TsRuleMatch(node, message);
            }
        }
    }

    /// <summary><c>eval(code)</c> and <c>new Function(…, code)</c>.</summary>
    private static string? Evaluated(string name, IReadOnlyList<TsNode> arguments)
    {
        if (name is not ("eval" or "Function") || arguments.FirstOrDefault(a => !StringFlow.IsConstant(a)) is not { } code)
        {
            return null;
        }

        var what = name == "eval" ? "eval" : "new Function";
        var how = StringFlow.HowBuilt(code) is { } built ? $"is built with {built}" : "is not a constant";
        return $"The code run by {what} {how} (CWE-95): whoever controls the value runs their own JavaScript. Parse data with JSON.parse, or call a function chosen from a fixed list.";
    }

    /// <summary><c>setTimeout("…" + x)</c>: a string timer runs its string as code.</summary>
    private static string? Timer(string name, IReadOnlyList<TsNode> arguments) =>
        Timers.Contains(name) && arguments.Count > 0 && StringFlow.HowBuilt(arguments[0]) is { } how
            ? $"{name} is given a string built with {how} (CWE-95), which it runs as code. Pass a function instead."
            : null;

    private static string? Vm(TsSyntaxTree tree, TsNode callee, IReadOnlyList<TsNode> arguments) =>
        tree.Resolve(callee) is { Module: "vm", Name: var name } && VmFunctions.Contains(name)
            && arguments.Count > 0 && !StringFlow.IsConstant(arguments[0])
            ? $"vm.{name} runs code that is not a constant (CWE-95). The vm module is not a security boundary: never run code that users can influence."
            : null;

    /// <summary><c>eval</c>, <c>window.eval</c>, <c>globalThis.setTimeout</c>…: the global's name, or null.</summary>
    private static string? GlobalName(TsNode callee) => callee.Kind switch
    {
        "identifier" => callee.Text,
        "member_expression" when callee.Field("object") is { Kind: "identifier" } owner && Globals.Contains(owner.Text) => callee.Field("property")?.Text,
        _ => null,
    };
}
