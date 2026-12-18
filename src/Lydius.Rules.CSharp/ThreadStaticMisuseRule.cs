using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>[ThreadStatic]</c> fields used in a way that does not work (CWE-567): on an instance field the attribute is
/// ignored, so the field is shared as usual; and an initializer on a static one runs once, on the thread that
/// initializes the type, so every other thread sees the default value. Use <c>ThreadLocal&lt;T&gt;</c> with a factory,
/// or initialize lazily on each thread.
/// </summary>
[LydiusRule(
    "csharp/thread-static-misuse",
    FindingKind.Sast,
    "ThreadStatic misuse",
    Severity.Medium,
    "[ThreadStatic] on instance fields, where it is ignored, and on fields with an initializer, which runs on one thread only.",
    HelpUri = "https://cwe.mitre.org/data/definitions/567.html",
    Group = "Reliability")]
public sealed class ThreadStaticMisuseRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var field in root.DescendantNodes().OfType<FieldDeclarationSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (field.AttributeLists.SelectMany(l => l.Attributes).FirstOrDefault(a => Expressions.NameOf(a.Name) is "ThreadStatic" or "ThreadStaticAttribute") is not { } attribute)
            {
                continue;
            }

            if (!field.Modifiers.Any(SyntaxKind.StaticKeyword))
            {
                yield return new RuleMatch(
                    attribute,
                    "[ThreadStatic] is ignored on an instance field, so this field is shared like any other (CWE-567). Make the field static, or use ThreadLocal<T>.");
                continue;
            }

            foreach (var variable in field.Declaration.Variables.Where(v => v.Initializer is not null))
            {
                yield return new RuleMatch(
                    variable,
                    $"The initializer of [ThreadStatic] field '{variable.Identifier.ValueText}' runs once, on the thread that initializes the type; every other thread sees the default value (CWE-567). Use ThreadLocal<T> with a factory, or initialize the field lazily on each thread.");
            }
        }
    }
}
