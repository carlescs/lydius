using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>Math.random()</c> producing a secret: its result lands in a variable, property, field or argument named like a
/// token, password, salt, nonce, OTP or key (<see cref="SecretNames"/>), or the call sits in a function named that way
/// (<c>generateResetToken()</c>). <c>Math.random</c> is fine for animations, sampling and jitter, so other uses are
/// not reported.
/// </summary>
[LydiusRule(
    "typescript/insecure-random",
    FindingKind.Sast,
    "Insecure randomness",
    Severity.Medium,
    "Math.random() used to make tokens, passwords, keys, salts or codes.",
    HelpUri = "https://cwe.mitre.org/data/definitions/338.html",
    Group = "Cryptography",
    IsSecurityHotspot = true)]
public sealed class InsecureRandomRule : ITypeScriptRule
{
    /// <summary>Calls the random value passes through on its way to where it is stored.</summary>
    private static readonly HashSet<string> Transparent = new(StringComparer.Ordinal)
    {
        "floor", "round", "ceil", "trunc", "abs", "String", "Number", "parseInt", "toString", "substring", "substr", "slice", "padStart",
        "padEnd", "replace", "toFixed", "join", "concat", "map", "from", "repeat", "charAt", "fromCharCode", "toUpperCase", "toLowerCase", "push",
    };

    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var call in tree.Root.Descendants("call_expression"))
        {
            if (call.Field("function") is not { } callee || TsSyntaxTree.Unwrap(callee).Text is not ("Math.random" or "window.Math.random" or "globalThis.Math.random"))
            {
                continue;
            }

            if (TargetName(call) is { } target && SecretNames.IsSecretName(target)
                || Calls.EnclosingFunction(call) is { } function && Calls.FunctionName(function) is { } name && SecretNames.IsSecretName(name))
            {
                yield return new TsRuleMatch(
                    call,
                    "Math.random() is predictable: its output can be guessed from a few values, so it must not make tokens, passwords, keys or salts (CWE-338). Use crypto.randomBytes, crypto.randomUUID or crypto.getRandomValues.");
            }
        }
    }

    /// <summary>Where the value goes: the variable, property, field, key or call argument it ends up in.</summary>
    private static string? TargetName(TsNode call)
    {
        var from = call;
        foreach (var current in call.Ancestors())
        {
            if (Stops(current))
            {
                return null;
            }

            if (Names(current, from) is { } named)
            {
                return named.Name;
            }

            from = current;
        }

        return null;
    }

    /// <summary>Statements and functions end the search: the value is not stored where it is computed.</summary>
    private static bool Stops(TsNode node) =>
        node.Kind is "expression_statement" or "return_statement" or "statement_block" or "program" or "class_body" || Calls.IsFunction(node);

    /// <summary>The name a node gives to the value coming from <paramref name="from"/>; null when the value passes through.</summary>
    private static Target? Names(TsNode node, TsNode from) => node.Kind switch
    {
        "variable_declarator" => new(node.Field("name") is { Kind: "identifier" } name ? name.Text : null),
        "assignment_expression" or "augmented_assignment_expression" => new(node.Field("left") is { } left ? Calls.Name(left) : null),
        "pair" => new(node.Field("key") is { } key ? Calls.Name(key) : null),
        "public_field_definition" or "field_definition" => new((node.Field("name") ?? node.Field("property")) is { } field ? Calls.Name(field) : null),
        "jsx_attribute" => new(node.NamedChildren.FirstOrDefault()?.Text),
        "call_expression" or "new_expression" when from.Kind == "arguments" => Argument(node),
        _ => null,
    };

    /// <summary>A value passed to a call is named by the function (<c>setToken(…)</c>), unless it only reshapes it (<c>Math.floor</c>).</summary>
    private static Target? Argument(TsNode call) => Calls.CalleeName(call) is { } callee && !Transparent.Contains(callee) ? new(callee) : null;

    private sealed record Target(string? Name);
}
