using System.Runtime.CompilerServices;
using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Possible <c>NullReferenceException</c>s, found by the compiler's own nullable flow analysis (warning CS8602),
/// run with nullable analysis on even in projects that leave it off. A value is "maybe null" after a null check,
/// <c>as</c>, <c>?.</c>, an assignment of null or a call annotated to return null (<c>FirstOrDefault()</c>,
/// <c>GetValueOrDefault</c>, …), and is reported where it is dereferenced on a path that did not rule null out.
/// <para>
/// Only locals, parameters and expressions (a call, a cast) are reported, not fields and properties: the
/// <c>if (_cache == null) Load(); _cache.Get(…)</c> pattern sets them in another method, which the analysis
/// does not follow. Code under <c>#nullable disable</c>, or a project that turns CS8602 off, is respected.
/// </para>
/// </summary>
[LydiusRule(
    "csharp/null-dereference",
    FindingKind.Sast,
    "Possible null dereference",
    Severity.Low,
    "Locals, parameters and call results that may be null where they are dereferenced, found by the compiler's nullable analysis.",
    HelpUri = "https://cwe.mitre.org/data/definitions/476.html",
    Group = "Reliability")]
public sealed class NullDereferenceRule : ICSharpRule
{
    private const string DereferenceOfPossiblyNull = "CS8602";

    /// <summary>The project's compilation with nullable analysis on, made once per compilation.</summary>
    private static readonly ConditionalWeakTable<Compilation, Compilation> WithNullable = [];

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        // Nullable analysis needs C# 8 (a project on an older language version cannot have it).
        if (root.SyntaxTree.Options is CSharpParseOptions { LanguageVersion: < LanguageVersion.CSharp8 }
            || model.Compilation is not CSharpCompilation compilation)
        {
            yield break;
        }

        var nullableModel = compilation.Options.NullableContextOptions.WarningsEnabled()
            ? model
            : WithNullable.GetValue(compilation, c => c.WithOptions(((CSharpCompilationOptions)c.Options).WithNullableContextOptions(NullableContextOptions.Enable)))
                .GetSemanticModel(root.SyntaxTree);

        foreach (var diagnostic in nullableModel.GetMethodBodyDiagnostics(null, ct))
        {
            if (diagnostic.Id != DereferenceOfPossiblyNull || diagnostic.Severity == DiagnosticSeverity.Hidden
                || root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true) is not ExpressionSyntax receiver
                || IsMember(receiver, nullableModel, ct))
            {
                continue;
            }

            var text = receiver.ToString();
            yield return new RuleMatch(
                Dereference(receiver),
                $"'{(text.Length > 60 ? text[..57] + "..." : text)}' may be null here, and dereferencing it throws a NullReferenceException (CWE-476). Check it for null first, or use ?. or ??.");
        }
    }

    /// <summary>Fields and properties (also <c>this.x</c>, <c>a.B</c>): possibly set elsewhere, so not reported.</summary>
    private static bool IsMember(ExpressionSyntax receiver, SemanticModel model, CancellationToken ct)
    {
        while (receiver is ParenthesizedExpressionSyntax p)
        {
            receiver = p.Expression;
        }

        return model.GetSymbolInfo(receiver, ct).Symbol is IFieldSymbol or IPropertySymbol or IEventSymbol;
    }

    /// <summary>The dereference itself (<c>x.Length</c>, <c>x.Trim()</c>, <c>x[0]</c>) rather than <c>x</c>, so two in a member get different fingerprints.</summary>
    private static ExpressionSyntax Dereference(ExpressionSyntax receiver)
    {
        ExpressionSyntax node = receiver;
        while (node.Parent is ParenthesizedExpressionSyntax parent)
        {
            node = parent;
        }

        return node.Parent switch
        {
            MemberAccessExpressionSyntax { Parent: InvocationExpressionSyntax invocation } access when access.Expression == node && invocation.Expression == access => invocation,
            MemberAccessExpressionSyntax access when access.Expression == node => access,
            ElementAccessExpressionSyntax element when element.Expression == node => element,
            _ => receiver,
        };
    }
}
