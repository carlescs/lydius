using System.Text.RegularExpressions;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@RequestMapping(method = RequestMethod.GET)</c>, which <c>@GetMapping</c> says.
/// </summary>
[LydiusRule(
    "java/request-mapping-variant",
    FindingKind.Sast,
    "@RequestMapping with one method",
    Severity.Info,
    "@RequestMapping(method = RequestMethod.GET), which @GetMapping says.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4488",
    Group = "Spring",
    IsCodeSmell = true)]
public sealed class RequestMappingVariantRule() : JavaNodeRule("annotation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.AnnotationName(node) == "RequestMapping" && J.Element(node, "method")?.Text is { } method && Regex.Match(method, @"^\{?\s*(?:RequestMethod\.)?(GET|POST|PUT|DELETE|PATCH)\s*\}?$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)) is { Success: true } match && node.Parent?.Parent?.Kind == "method_declaration" ? At(node, $"Write @{match.Groups[1].Value[0]}{match.Groups[1].Value[1..].ToLowerInvariant()}Mapping.") : null;
}
