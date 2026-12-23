using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>[DebuggerDisplay("{Name}")]</c> with a member the type does not have: the debugger shows an error instead.
/// </summary>
[LydiusRule(
    "csharp/debugger-display-member",
    FindingKind.Sast,
    "DebuggerDisplay names a missing member",
    Severity.Low,
    "[DebuggerDisplay(\"{Name}\")] with a member the type does not have: the debugger shows an error instead.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4545",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class DebuggerDisplayMemberRule : CSharpNodeRule<AttributeSyntax>
{
    protected override RuleMatch? Check(AttributeSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (Facts.AttributeName(node) != "DebuggerDisplay" || node.ArgumentList?.Arguments.FirstOrDefault()?.Expression is not LiteralExpressionSyntax text
            || node.Parent?.Parent is not TypeDeclarationSyntax type || model.GetDeclaredSymbol(type, ct) is not INamedTypeSymbol symbol)
        {
            return null;
        }

        for (var parent = symbol; parent is not null; parent = parent.BaseType)
        {
            if (parent.TypeKind == TypeKind.Error)
            {
                return null;
            }
        }

        foreach (System.Text.RegularExpressions.Match match in System.Text.RegularExpressions.Regex.Matches(text.Token.ValueText, @"\{(\w+)(,\w+)?\}", System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1)))
        {
            var name = match.Groups[1].Value;
            if (name != "this" && !Members(symbol).Contains(name, StringComparer.Ordinal))
            {
                return At(text, $"{symbol.Name} has no member {name}, so the debugger shows an error.");
            }
        }

        return null;
    }

    private static IEnumerable<string> Members(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            foreach (var name in current.MemberNames)
            {
                yield return name;
            }
        }
    }
}
