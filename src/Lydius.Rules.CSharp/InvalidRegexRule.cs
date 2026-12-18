using System.Text.RegularExpressions;
using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Constant regular expression patterns that .NET cannot parse (<c>new Regex("[a-z")</c>, <c>Regex.IsMatch(s, "(?&lt;x")</c>):
/// every use throws an <c>ArgumentException</c> at run time (CWE-185). Checks the pattern of <c>Regex</c>
/// constructors and static methods, with the <c>RegexOptions</c> given when they are constant. <c>[GeneratedRegex]</c>
/// patterns are checked by the compiler already.
/// </summary>
[LydiusRule(
    "csharp/invalid-regex",
    FindingKind.Sast,
    "Invalid regular expression",
    Severity.Medium,
    "Constant Regex patterns that do not parse, which throw at run time.",
    HelpUri = "https://cwe.mitre.org/data/definitions/185.html",
    Group = "Reliability")]
public sealed class InvalidRegexRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            if (node is not (InvocationExpressionSyntax or BaseObjectCreationExpressionSyntax)
                || model.GetSymbolInfo(node, ct).Symbol is not IMethodSymbol method
                || TypeRef.From(method.ContainingType)?.Is("System.Text.RegularExpressions.Regex") != true)
            {
                continue;
            }

            var arguments = node switch
            {
                InvocationExpressionSyntax invocation => invocation.ArgumentList,
                BaseObjectCreationExpressionSyntax creation => creation.ArgumentList,
                _ => null,
            };
            if (CallTarget.FindArgument(arguments, method, "pattern", -1) is not { } patternArgument
                || model.GetConstantValue(patternArgument.Expression, ct) is not { HasValue: true, Value: string pattern })
            {
                continue;
            }

            if (Options(arguments, method, model, ct) is not { } options)
            {
                continue; // options decide how the pattern parses (IgnorePatternWhitespace, ECMAScript)
            }

            if (ParseError(pattern, options) is { } error)
            {
                yield return new RuleMatch(
                    patternArgument,
                    $"This regular expression does not parse ({error}), so every use throws an ArgumentException at run time (CWE-185). Fix the pattern.");
            }
        }
    }

    /// <summary>The constant options of the call (None when it has none), or null when they are not constant.</summary>
    private static RegexOptions? Options(ArgumentListSyntax? arguments, IMethodSymbol method, SemanticModel model, CancellationToken ct)
    {
        if (CallTarget.FindArgument(arguments, method, "options", -1) is not { } optionsArgument)
        {
            return RegexOptions.None;
        }

        return model.GetConstantValue(optionsArgument.Expression, ct) is { HasValue: true, Value: int value }
            ? (RegexOptions)value & ~RegexOptions.Compiled & ~RegexOptions.NonBacktracking
            : null;
    }

    private static string? ParseError(string pattern, RegexOptions options)
    {
        try
        {
            // Parsing only: the pattern is never run, so no timeout is needed beyond the safety default.
            _ = new Regex(pattern, options, TimeSpan.FromSeconds(1));
            return null;
        }
        catch (RegexParseException e)
        {
            return e.Error.ToString();
        }
        catch (ArgumentException e)
        {
            return e.Message;
        }
    }
}
