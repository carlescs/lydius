using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>_.map</c>, <c>_.isArray</c>, <c>_.keys</c> and others that arrays and objects have themselves.
/// </summary>
[LydiusRule(
    "typescript/lodash-for-native",
    FindingKind.Sast,
    "Lodash for what JavaScript has",
    Severity.Info,
    "_.map, _.isArray, _.keys and others that arrays and objects have themselves.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-8907",
    Group = "Modernization",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LodashForNativeRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.Receiver(node) is { Kind: "identifier", Text: "_" or "lodash" } && Calls.CalleeName(node) is "map" or "filter" or "forEach" or "each" or "reduce" or "find" or "findIndex" or "some" or "every" or "includes" or "indexOf" or "isArray" or "isNaN" or "isNull" or "isUndefined" or "isNil" or "isFunction" or "isString" or "keys" or "values" or "entries" or "assign" or "concat" or "join" or "slice" or "reverse" or "trim" or "toUpper" or "toLower" or "startsWith" or "endsWith" or "repeat" or "replace" or "split" or "head" or "first" or "last" or "uniq" or "flatten" or "compact" or "noop" or "max" or "min" ? At(node, "JavaScript has this itself, so the package can be left out.") : null;
}
