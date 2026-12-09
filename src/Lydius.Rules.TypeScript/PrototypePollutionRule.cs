using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Recursive merges and deep copies that write every key of a source object: <c>target[key] = …</c> where
/// <c>key</c> comes from <c>for…in</c>, or from <c>Object.keys</c>/<c>entries</c> (a <c>for…of</c> or a
/// <c>forEach</c>), in a function that calls itself on <c>target[key]</c>. Merging a parsed <c>{"__proto__": {…}}</c> this way walks into
/// <c>Object.prototype</c> and changes every object. Not reported: functions that mention <c>__proto__</c>,
/// <c>constructor</c> or <c>prototype</c> as a string (a skip list), shallow copies and deep clones (no recursion into
/// <c>target[key]</c>: they only change the target's own prototype), and keys that are constants. <c>hasOwnProperty</c> is no guard: <c>JSON.parse</c>
/// makes <c>__proto__</c> an own property.
/// </summary>
[LydiusRule(
    "typescript/prototype-pollution",
    FindingKind.Sast,
    "Prototype pollution",
    Severity.High,
    "Recursive merges or deep copies that write every key of a source object without skipping __proto__, constructor and prototype.",
    HelpUri = "https://cwe.mitre.org/data/definitions/1321.html",
    Group = "Injection")]
public sealed class PrototypePollutionRule : ITypeScriptRule
{
    private static readonly HashSet<string> GuardKeys = new(StringComparer.Ordinal) { "__proto__", "constructor", "prototype" };

    private static readonly HashSet<string> KeyFunctions = new(StringComparer.Ordinal)
    {
        "Object.keys", "Object.entries", "Object.getOwnPropertyNames", "Reflect.ownKeys",
    };

    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var assignment in tree.Root.Descendants("assignment_expression"))
        {
            if (assignment.Field("left") is not { Kind: "subscript_expression" } left
                || left.Field("index") is not { } index || TsSyntaxTree.Unwrap(index) is not { Kind: "identifier" } key
                || assignment.Field("right") is not { } right || StringFlow.IsConstant(right)
                || KeySource(key) is not { } source || source.Text == left.Field("object")?.Text
                || NamedFunction(assignment) is not ({ } function, { } name)
                || !RecursesInto(function, name, left) || HasGuard(function))
            {
                continue;
            }

            yield return new TsRuleMatch(
                assignment,
                $"{name} copies every key of an object recursively without skipping __proto__, constructor and prototype (CWE-1321): merging a parsed {{\"__proto__\": …}} changes Object.prototype, and with it every object. Skip those keys, or build the target with Object.create(null).");
        }
    }

    /// <summary>
    /// The object whose keys a key comes from: the object of <c>for…in</c>, or of <c>Object.keys</c>/<c>entries</c> in a
    /// <c>for…of</c> or <c>forEach</c>; null when the key comes from elsewhere. A walk that writes back into the object
    /// it reads (<c>obj[key] = revive(obj[key])</c>) copies nothing from another object, and is not reported.
    /// </summary>
    private static TsNode? KeySource(TsNode key)
    {
        foreach (var ancestor in key.Ancestors())
        {
            switch (ancestor.Kind)
            {
                case "for_in_statement" when ancestor.Field("left") is { } bound && Binds(bound, key.Text):
                    return LoopSource(ancestor);

                case "arrow_function" or "function_expression" or "function" when Binds(Parameters(ancestor), key.Text):
                    return ancestor.Parent is { Kind: "arguments" } arguments && arguments.Parent is { Kind: "call_expression" } loop
                        && Calls.CalleeName(loop) == "forEach" && Calls.Receiver(loop) is { } keys ? KeysOf(keys) : null;
            }
        }

        return null;
    }

    /// <summary>The innermost function with a name around a node: a <c>forEach</c> callback has none, its merge function does.</summary>
    private static (TsNode? Function, string? Name) NamedFunction(TsNode node) => node.Ancestors().Where(Calls.IsFunction)
        .Select(f => (f, Calls.FunctionName(f)))
        .FirstOrDefault(f => f.Item2 is not null);

    private static TsNode? Parameters(TsNode function) => function.Field("parameters") ?? function.Field("parameter");

    /// <summary>Whether a loop variable, parameter list or pattern binds the name first: <c>key</c>, <c>[key, value]</c>, <c>(key) =></c>.</summary>
    private static bool Binds(TsNode? pattern, string name)
    {
        if (pattern is null)
        {
            return false;
        }

        if (pattern.Kind == "identifier")
        {
            return pattern.Text == name;
        }

        var first = pattern.NamedChildren.FirstOrDefault(c => c.Kind != "comment");
        return first is not null && (first.Text == name || first.Kind is "required_parameter" or "optional_parameter" or "array_pattern" && Binds(first.Field("pattern") ?? first, name));
    }

    /// <summary>The object of <c>for (k in o)</c>, or of <c>for (k of Object.keys(o))</c>.</summary>
    private static TsNode? LoopSource(TsNode loop)
    {
        if (loop.Field("right") is not { } over)
        {
            return null;
        }

        var isForIn = loop.Field("operator")?.Text == "in" || loop.Children.Any(c => !c.IsNamed && c.Text == "in");
        return isForIn ? TsSyntaxTree.Unwrap(over) : KeysOf(over);
    }

    /// <summary>The object of <c>Object.keys(o)</c> and the like.</summary>
    private static TsNode? KeysOf(TsNode expression)
    {
        if (TsSyntaxTree.Unwrap(expression) is not { Kind: "call_expression" } call || call.Field("function") is not { } f || !KeyFunctions.Contains(f.Text))
        {
            return null;
        }

        return StringFlow.Arguments(call) is [var o, ..] ? TsSyntaxTree.Unwrap(o) : null;
    }

    /// <summary>
    /// Whether the function calls itself on <c>target[key]</c>, as a merge does: for the key <c>__proto__</c>, that
    /// value is <c>Object.prototype</c>. A deep clone recurses into the source only, and writes to a fresh object.
    /// </summary>
    private static bool RecursesInto(TsNode function, string name, TsNode target) => function.Descendants("call_expression").Any(c =>
        c.Field("function") is { } callee && TsSyntaxTree.Unwrap(callee) is var f
            && (f.Kind == "identifier" && f.Text == name || f.Kind == "member_expression" && f.Field("property")?.Text == name && f.Field("object")?.Kind == "this")
            && StringFlow.Arguments(c).Any(a => a.Text == target.Text || a.Descendants("subscript_expression").Any(s => s.Text == target.Text)));

    private static bool HasGuard(TsNode function) =>
        function.Descendants("string").Any(s => TsSyntaxTree.StringValue(s) is { } value && GuardKeys.Contains(value));
}
