using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Route templates with a backslash (<c>[Route(@"api\orders")]</c>): URLs separate segments with <c>/</c>, so the
/// route never matches.
/// </summary>
[LydiusRule(
    "csharp/backslash-in-route",
    FindingKind.Sast,
    "Backslash in a route",
    Severity.Medium,
    "Route templates with a backslash ([Route(@\"api\\orders\")]): URLs separate segments with /, so the route never matches.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6930",
    Group = "Reliability")]
public sealed class BackslashInRouteRule : CSharpNodeRule<AttributeSyntax>
{
    protected override RuleMatch? Check(AttributeSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.AttributeName(node) is "Route" or "HttpGet" or "HttpPost" or "HttpPut" or "HttpDelete" or "HttpPatch" or "HttpHead" or "HttpOptions"
            && node.ArgumentList?.Arguments.FirstOrDefault(a => a.NameEquals is null)?.Expression is LiteralExpressionSyntax { Token.ValueText: { } route } template
            && RemoveConstraints(route).Contains('\\')
            ? At(template, "URLs separate segments with /, so a route with a backslash never matches. Use /.")
            : null;

    /// <summary>Regular expression constraints may hold backslashes: <c>{id:regex(^\\d+$)}</c>.</summary>
    private static string RemoveConstraints(string route) => System.Text.RegularExpressions.Regex.Replace(route, @"\{.*\}", string.Empty, System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1));
}
