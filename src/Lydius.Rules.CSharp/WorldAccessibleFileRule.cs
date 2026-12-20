using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Files and folders opened up to every user of the machine (CWE-732): <c>UnixFileMode.OtherWrite</c>,
/// <c>OtherRead</c> or <c>OtherExecute</c> passed to <c>File.SetUnixFileMode</c>, <c>Directory.CreateDirectory</c> or set
/// as <c>UnixCreateMode</c>, and Windows access rules granting <c>Everyone</c> (by name or as
/// <c>WellKnownSidType.WorldSid</c>) access. Other users can then read secrets from the file, or change it.
/// </summary>
[LydiusRule(
    "csharp/world-accessible-file",
    FindingKind.Sast,
    "File accessible to everyone",
    Severity.Medium,
    "Unix file modes for other users and Windows access rules for Everyone.",
    HelpUri = "https://cwe.mitre.org/data/definitions/732.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class WorldAccessibleFileRule : ICSharpRule
{
    private static readonly string[] AccessRules =
    [
        "System.Security.AccessControl.FileSystemAccessRule", "System.Security.AccessControl.RegistryAccessRule",
        "System.Security.AccessControl.MutexAccessRule", "System.Security.AccessControl.SemaphoreAccessRule",
        "System.IO.Pipes.PipeAccessRule",
    ];

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            switch (node)
            {
                case MemberAccessExpressionSyntax { Name.Identifier.ValueText: "OtherRead" or "OtherWrite" or "OtherExecute" } access
                    when IsUnixFileMode(access, model, ct) && access.Parent is not MemberAccessExpressionSyntax && !IsTest(access):
                    yield return new RuleMatch(
                        access,
                        $"'UnixFileMode.{access.Name.Identifier.ValueText}' gives every user of the machine access to this file or folder (CWE-732). Grant only the owner (and the group, if needed).");
                    break;

                case BaseObjectCreationExpressionSyntax { ArgumentList.Arguments: [var who, ..] } creation
                    when IsAccessRule(creation, model, ct) && IsEveryone(who.Expression, model, ct) && !Denies(creation):
                    yield return new RuleMatch(
                        creation,
                        "This access rule grants Everyone access, so every user of the machine can use the object (CWE-732). Grant access to the users or groups that need it.");
                    break;
            }
        }
    }

    private static bool IsUnixFileMode(MemberAccessExpressionSyntax access, SemanticModel model, CancellationToken ct) =>
        (model.GetSymbolInfo(access, ct).Symbol is IFieldSymbol field ? TypeRef.From(field.ContainingType) : TypeRef.FromSyntax(access.Expression))
            ?.Is("System.IO.UnixFileMode") == true;

    /// <summary>Checking a mode (<c>(mode &amp; UnixFileMode.OtherWrite) != 0</c>) or taking a bit away (<c>&amp; ~…</c>) is fine.</summary>
    private static bool IsTest(SyntaxNode node)
    {
        for (var current = node.Parent; current is ExpressionSyntax; current = current.Parent)
        {
            if (current is PrefixUnaryExpressionSyntax { RawKind: (int)Microsoft.CodeAnalysis.CSharp.SyntaxKind.BitwiseNotExpression }
                or BinaryExpressionSyntax { RawKind: (int)Microsoft.CodeAnalysis.CSharp.SyntaxKind.BitwiseAndExpression or (int)Microsoft.CodeAnalysis.CSharp.SyntaxKind.EqualsExpression or (int)Microsoft.CodeAnalysis.CSharp.SyntaxKind.NotEqualsExpression }
                or InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "HasFlag" } })
            {
                return true;
            }
        }

        return node.Parent is ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "HasFlag" } } };
    }

    private static bool IsAccessRule(BaseObjectCreationExpressionSyntax creation, SemanticModel model, CancellationToken ct) =>
        TypeRef.From(model.GetTypeInfo(creation, ct).Type) is { } type ? type.IsAny(AccessRules)
        : creation is ObjectCreationExpressionSyntax { Type: var written } && TypeRef.FromSyntax(written) is { } byName && byName.IsAny(AccessRules);

    private static bool IsEveryone(ExpressionSyntax expression, SemanticModel model, CancellationToken ct)
    {
        if (model.GetConstantValue(expression, ct) is { HasValue: true, Value: string name })
        {
            return name.Equals("Everyone", StringComparison.OrdinalIgnoreCase) || name == "S-1-1-0";
        }

        // new SecurityIdentifier(WellKnownSidType.WorldSid, null), possibly through a local.
        if (model.GetSymbolInfo(expression, ct).Symbol is ILocalSymbol local
            && local.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(ct) is VariableDeclaratorSyntax { Initializer.Value: var value })
        {
            expression = value;
        }

        return expression.DescendantNodesAndSelf().OfType<MemberAccessExpressionSyntax>().Any(m => m.Name.Identifier.ValueText == "WorldSid");
    }

    private static bool Denies(BaseObjectCreationExpressionSyntax creation) =>
        creation.ArgumentList!.Arguments.Any(a => a.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Deny" });
}
