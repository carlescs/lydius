using Lydius.Analyzers.CSharp;
using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// String literals used as credentials, whatever their entropy (the secrets analyzer finds random-looking
/// ones anywhere; this rule finds weak ones where the code makes their role clear):
/// <list type="bullet">
/// <item>assigned to a variable, field, property or named argument called password, secret, apiKey, token…;</item>
/// <item>passed to a parameter with such a name (<c>new NetworkCredential("svc", "hunter2")</c>);</item>
/// <item>for keys and tokens (machine-generated, so random), only values of 8+ characters with a digit;</item>
/// <item>a connection string literal with <c>Password=</c> or <c>Pwd=</c> (Low when the server is local).</item>
/// </list>
/// </summary>
[LydiusRule(
    CSharpAnalyzer.HardcodedCredentialRuleId,
    FindingKind.Sast,
    "Hardcoded credential",
    Severity.High,
    "String literals in password, secret or token variables, credential parameters and connection strings.",
    HelpUri = "https://cwe.mitre.org/data/definitions/798.html",
    Group = "Authentication and sessions")]
public sealed class HardcodedCredentialRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        var reported = new HashSet<SyntaxNode>();
        foreach (var node in root.DescendantNodes())
        {
            if (NamedValue(node, model, ct) is var (name, value)
                && Literal(value, model, ct) is { } text && CredentialHeuristics.IsCredential(name, text))
            {
                reported.Add(value);
                yield return Match(node, name);
            }
        }

        foreach (var match in ConnectionStrings(root, reported))
        {
            yield return match;
        }
    }

    /// <summary>
    /// The value <paramref name="node"/> gives something named: a variable, property, assigned member, anonymous object
    /// member or parameter.
    /// </summary>
    private static (string Name, ExpressionSyntax Value)? NamedValue(SyntaxNode node, SemanticModel model, CancellationToken ct) => node switch
    {
        VariableDeclaratorSyntax { Initializer.Value: var value } declarator => (declarator.Identifier.ValueText, value),
        PropertyDeclarationSyntax { Initializer.Value: var value } property => (property.Identifier.ValueText, value),
        AssignmentExpressionSyntax { Left: var left, Right: var value } assignment
            when assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) && Name(left) is { } name => (name, value),
        AnonymousObjectMemberDeclaratorSyntax { NameEquals.Name.Identifier.ValueText: var name, Expression: var value } => (name, value),
        ArgumentSyntax argument when ParameterName(argument, model, ct) is { } parameter => (parameter, argument.Expression),
        _ => null,
    };

    /// <summary>Connection strings: literals (or the literal parts of interpolated strings) with Password=… or Pwd=….</summary>
    private static IEnumerable<RuleMatch> ConnectionStrings(SyntaxNode root, HashSet<SyntaxNode> reported)
    {
        foreach (var node in root.DescendantNodes())
        {
            var text = node switch
            {
                LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.StringLiteralExpression) => literal.Token.ValueText,
                InterpolatedStringTextSyntax part => part.TextToken.ValueText,
                _ => null,
            };
            if (text is null || reported.Contains(node))
            {
                continue;
            }

            if (CredentialHeuristics.ConnectionStringPassword(text) is { } local)
            {
                yield return new RuleMatch(node, CredentialHeuristics.ConnectionStringMessage(local), local ? Core.Findings.Severity.Low : null);
            }
        }
    }

    private static RuleMatch Match(SyntaxNode node, string name) => new(node, CredentialHeuristics.Message(name));

    /// <summary>The string a literal (or constant) expression holds; null for anything computed at run time.</summary>
    private static string? Literal(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        expression is LiteralExpressionSyntax or BinaryExpressionSyntax
        && model.GetConstantValue(expression, ct) is { HasValue: true, Value: string text }
            ? text
            : null;

    private static string? Name(ExpressionSyntax expression) => expression switch
    {
        IdentifierNameSyntax id => id.Identifier.ValueText,
        MemberAccessExpressionSyntax m => m.Name.Identifier.ValueText,
        MemberBindingExpressionSyntax b => b.Name.Identifier.ValueText,
        _ => null,
    };

    private static string? ParameterName(ArgumentSyntax argument, SemanticModel model, CancellationToken ct)
    {
        if (argument.NameColon is { } named)
        {
            return named.Name.Identifier.ValueText;
        }

        if (argument.Parent is not ArgumentListSyntax { Parent: { } call } list
            || model.GetSymbolInfo(call, ct).Symbol is not IMethodSymbol method)
        {
            return null;
        }

        var index = list.Arguments.IndexOf(argument);
        if (index < method.Parameters.Length)
        {
            return method.Parameters[index].Name;
        }

        return method.Parameters.LastOrDefault() is { IsParams: true } last ? last.Name : null;
    }
}
