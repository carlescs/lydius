using System.Globalization;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Body parsers and upload handlers (<c>express.json</c>, <c>multer</c>, <c>formidable</c>) with a limit above 100
/// MB, and <c>multer</c> without <c>limits</c>.
/// </summary>
[LydiusRule(
    "typescript/large-request-accepted",
    FindingKind.Sast,
    "Request size limit missing or too high",
    Severity.Low,
    "Body parsers and upload handlers (express.json, multer, formidable) with a limit above 100 MB, and multer without limits.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5693",
    Group = "Denial of service",
    IsSecurityHotspot = true)]
public sealed class LargeRequestAcceptedRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("function") is { Kind: "identifier" } callee && node.Tree.Resolve(callee) is { Module: "multer" } && (Ts.Args(node).Count == 0 || Ts.Args(node)[0].Kind == "object" && Ts.Option(Ts.Args(node)[0], "limits") is null && !Ts.Args(node)[0].NamedChildren.Any(c => c.Kind is "shorthand_property_identifier" or "spread_element")))
        {
            return At(node, "Uploads of any size are taken, which can fill the memory or disk. Set limits: { fileSize: … }.");
        }

        return Calls.CalleeName(node) is "json" or "urlencoded" or "raw" or "text" or "formidable" or "multer" && Ts.Args(node) is [{ Kind: "object" } options, ..]
            && (Ts.Option(options, "limit") ?? Ts.Option(options, "maxFileSize") ?? Ts.Option(Ts.Option(options, "limits"), "fileSize")) is { } limit && Megabytes(limit) > 100
            ? At(limit, "One request can use this much memory. Set a limit close to what you need.")
            : null;
    }

    private static double Megabytes(TsNode limit)
    {
        if (limit.Kind == "number")
        {
            return double.TryParse(limit.Text.Replace("_", string.Empty, StringComparison.Ordinal), CultureInfo.InvariantCulture, out var bytes) ? bytes / 1048576 : 0;
        }

        var text = TsSyntaxTree.StringValue(limit)?.Trim().ToUpperInvariant() ?? string.Empty;
        var unit = text.TrimStart('0', '1', '2', '3', '4', '5', '6', '7', '8', '9', '.');
        return double.TryParse(text[..^unit.Length], CultureInfo.InvariantCulture, out var amount) ? amount * (unit.Trim() switch { "GB" => 1024, "MB" => 1, "KB" => 1.0 / 1024, _ => 0 }) : 0;
    }
}
