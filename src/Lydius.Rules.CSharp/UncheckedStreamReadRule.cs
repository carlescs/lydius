using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>stream.Read(buffer, …)</c> and <c>ReadAsync</c> called as a statement, so the number of bytes read is dropped
/// (CWE-252): a stream may return fewer bytes than asked for, even before its end, and the rest of the buffer then
/// holds old data. Use the count, or <c>ReadExactly</c>/<c>ReadAtLeast</c>.
/// </summary>
[LydiusRule(
    "csharp/unchecked-stream-read",
    FindingKind.Sast,
    "Stream read count ignored",
    Severity.Low,
    "Stream.Read and ReadAsync calls whose byte count is dropped, although they may read fewer bytes than asked.",
    HelpUri = "https://cwe.mitre.org/data/definitions/252.html",
    Group = "Reliability")]
public sealed class UncheckedStreamReadRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var statement in root.DescendantNodes().OfType<ExpressionStatementSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            var expression = statement.Expression is AwaitExpressionSyntax awaited ? awaited.Expression : statement.Expression;
            if (expression is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Read" or "ReadAsync" } } invocation
                && invocation.ArgumentList.Arguments.Count > 0
                && CallTarget.Of(invocation, model, ct) is { } call
                && (call.ContainingType?.Is("System.IO.Stream") == true || call.ReceiverTypes.Any(t => t.Is("System.IO.Stream"))))
            {
                yield return new RuleMatch(
                    invocation,
                    $"'{call.Name}' may read fewer bytes than asked for, and this call drops the count, so the buffer may hold stale data (CWE-252). Use the returned count, or call ReadExactly/ReadAtLeast.");
            }
        }
    }
}
