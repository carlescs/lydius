using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// NoSQL injection (CWE-943) in MongoDB and Mongoose queries:
/// <list type="bullet">
/// <item>a filter whose value is request data as it arrived (<c>{ user: req.body.user }</c>): JSON bodies and
/// <c>qs</c> query strings carry objects, so <c>{"$ne": null}</c> turns an equality test into "anything" and skips a
/// password check;</item>
/// <item>the whole filter taken from the request (<c>find(req.query)</c>);</item>
/// <item>a <c>$where</c> JavaScript condition built from runtime values (High as well: it runs on the server).</item>
/// </list>
/// Values passed through a call (<c>String(…)</c>, a sanitizer, a schema's parse) or put into a template are strings,
/// and are not reported.
/// </summary>
[LydiusRule(
    "typescript/nosql-injection",
    FindingKind.Sast,
    "NoSQL injection",
    Severity.High,
    "MongoDB and Mongoose filters holding request data as it arrived (operator injection), and $where conditions built from runtime values.",
    HelpUri = "https://cwe.mitre.org/data/definitions/943.html",
    Group = "Injection")]
public sealed class NoSqlInjectionRule : ITypeScriptRule
{
    private static readonly HashSet<string> QueryMethods = new(StringComparer.Ordinal)
    {
        "find", "findOne", "findOneAndUpdate", "findOneAndDelete", "findOneAndReplace", "findOneAndRemove",
        "updateOne", "updateMany", "deleteOne", "deleteMany", "replaceOne", "countDocuments", "exists", "where",
    };

    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var call in tree.Root.Descendants("call_expression"))
        {
            ct.ThrowIfCancellationRequested();
            if (Calls.CalleeName(call) is not { } method || !QueryMethods.Contains(method) || Calls.Receiver(call) is null
                || StringFlow.Arguments(call) is not [var first, ..])
            {
                continue;
            }

            var filter = TsSyntaxTree.Unwrap(first);
            if (filter.Kind == "object")
            {
                if (WhereCondition(filter) is { } where)
                {
                    yield return new TsRuleMatch(where, $"The $where condition of {method} is JavaScript built from runtime values, which the database runs (CWE-943). Use query operators ($eq, $regex with an escaped value) instead of $where.");
                }
                else if (RawValue(filter) is { } value)
                {
                    yield return new TsRuleMatch(call, $"The filter of {method} holds {value.Text} as the request sent it: an object such as {{\"$ne\": null}} there matches every document (CWE-943). Convert it to the type you expect first (String(…)), or sanitize the input with express-mongo-sanitize.");
                }
            }
            else if (IsRawRequest(filter))
            {
                yield return new TsRuleMatch(call, $"The filter of {method} is {filter.Text}, as the request sent it, so the caller picks the fields and operators to query with (CWE-943). Build the filter from the fields you expect.");
            }
        }
    }

    /// <summary>A <c>$where</c> whose value is a string built at run time, or a function given request data.</summary>
    private static TsNode? WhereCondition(TsNode filter) => filter.NamedChildren.FirstOrDefault(p =>
        p.Kind == "pair" && p.Field("key") is { } key && Calls.Name(key) == "$where"
        && p.Field("value") is { } value && StringFlow.HowBuilt(value) is not null);

    /// <summary>A property value, in this object or one inside it, that is request data with nothing in between.</summary>
    private static TsNode? RawValue(TsNode filter, int depth = 0)
    {
        if (depth > 3)
        {
            return null;
        }

        foreach (var pair in filter.NamedChildren)
        {
            var value = pair.Kind switch
            {
                "pair" => pair.Field("value") is { } v ? TsSyntaxTree.Unwrap(v) : null,
                "shorthand_property_identifier" => pair,
                _ => null,
            };
            if (value is null)
            {
                continue;
            }

            if (value.Kind == "object" && RawValue(value, depth + 1) is { } nested)
            {
                return nested;
            }

            if (IsRawRequest(value))
            {
                return value;
            }
        }

        return null;
    }

    /// <summary>Request data read directly, or a variable given it directly (no call or template in between).</summary>
    private static bool IsRawRequest(TsNode value)
    {
        value = TsSyntaxTree.Unwrap(value);
        return value.Kind switch
        {
            "member_expression" or "subscript_expression" => RequestData.Contains(value),
            "identifier" or "shorthand_property_identifier" => StringFlow.Values(value) is { Count: > 0 } values
                ? values.All(v => TsSyntaxTree.Unwrap(v).Kind is "member_expression" or "subscript_expression") && values.Any(v => RequestData.Contains(v))
                : RequestData.Contains(value),
            _ => false,
        };
    }
}
