using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Process commands built from runtime values (see <see cref="StringFlow"/>): the file name or argument string
/// of <c>Process.Start(…)</c>, <c>new ProcessStartInfo(…)</c> and <c>ProcessStartInfo.FileName/Arguments</c>.
/// A built file name, or arguments handed to a shell (<c>cmd /c</c>, <c>sh -c</c>, PowerShell), is High:
/// the value can run commands. Arguments for any other program are Medium: the value can add options
/// (argument injection). <c>ArgumentList</c> passes each argument as-is and is not reported.
/// </summary>
[LydiusRule(
    "csharp/command-injection",
    FindingKind.Sast,
    "Command injection",
    Severity.High,
    "Process file names and argument strings built from runtime values and passed to Process.Start or ProcessStartInfo (Medium for arguments of a program that is not a shell).",
    HelpUri = "https://cwe.mitre.org/data/definitions/78.html",
    Group = "Injection")]
public sealed class CommandInjectionRule : ICSharpRule
{
    private const string Process = "System.Diagnostics.Process";
    private const string StartInfo = "System.Diagnostics.ProcessStartInfo";

    private static readonly HashSet<string> Shells = new(StringComparer.OrdinalIgnoreCase)
    {
        "cmd", "cmd.exe", "powershell", "powershell.exe", "pwsh", "pwsh.exe", "sh", "bash", "zsh", "dash", "ksh",
        "/bin/sh", "/bin/bash", "/bin/zsh", "/bin/dash", "/usr/bin/sh", "/usr/bin/bash", "/usr/bin/zsh", "/usr/bin/env",
    };

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            var (fileName, arguments, sink) = node switch
            {
                InvocationExpressionSyntax invocation => Start(invocation, model, ct),
                BaseObjectCreationExpressionSyntax creation => Constructor(creation, model, ct),
                AssignmentExpressionSyntax => Property(node, model, ct),
                _ => default,
            };

            if (fileName is not null && StringFlow.HowBuilt(fileName.Value, model, ct) is { } howFile)
            {
                yield return new RuleMatch(
                    node,
                    $"The program started by {sink} is built with {howFile} (CWE-78): the value decides what runs. Start a fixed program and check the value against a list of allowed ones.");
            }
            else if (arguments is not null && StringFlow.HowBuilt(arguments.Value, model, ct) is { } howArgs)
            {
                var shell = fileName?.Constant;
                yield return shell is not null && Shells.Contains(shell)
                    ? new RuleMatch(
                        node,
                        $"A command line for {shell}, passed to {sink}, is built with {howArgs} (CWE-78): shell syntax in the value runs other commands. Start the program directly and pass each value through ProcessStartInfo.ArgumentList.")
                    : new RuleMatch(
                        node,
                        $"Process arguments passed to {sink} are built with {howArgs} (CWE-88): spaces or quotes in the value add options. Pass each value through ProcessStartInfo.ArgumentList.",
                        Severity.Medium);
            }
        }
    }

    /// <summary>Process.Start(fileName) and Process.Start(fileName, arguments).</summary>
    private static (Part?, Part?, string?) Start(InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        if (CallTarget.Of(invocation, model, ct) is not { Name: "Start" } call || call.ContainingType is not { } type || !type.Is(Process)
            || invocation.ArgumentList.Arguments.Count == 0)
        {
            return default;
        }

        var file = call.Argument(invocation.ArgumentList, "fileName", 0);
        if (file is null || !IsString(file.Expression, model, ct))
        {
            return default;
        }

        var arguments = call.Argument(invocation.ArgumentList, "arguments", 1);
        return (Part.Of(file.Expression, model, ct), arguments is null || !IsString(arguments.Expression, model, ct) ? null : Part.Of(arguments.Expression, model, ct), "Process.Start");
    }

    /// <summary>new ProcessStartInfo(fileName, arguments).</summary>
    private static (Part?, Part?, string?) Constructor(BaseObjectCreationExpressionSyntax creation, SemanticModel model, CancellationToken ct)
    {
        if (TypeRef.From(model.GetTypeInfo(creation, ct).Type) is not { } type || !type.Is(StartInfo) || creation.ArgumentList is not { } list)
        {
            return default;
        }

        var constructor = model.GetSymbolInfo(creation, ct).Symbol as IMethodSymbol;
        var file = CallTarget.FindArgument(list, constructor, "fileName", 0);
        var arguments = CallTarget.FindArgument(list, constructor, "arguments", 1);
        if (file is null)
        {
            return default;
        }

        var argumentsPart = arguments is null ? null : Part.Of(arguments.Expression, model, ct);
        return (Part.Of(file.Expression, model, ct), argumentsPart, "new ProcessStartInfo");
    }

    /// <summary>startInfo.FileName = … and startInfo.Arguments = … (also in initializers). The file name is looked up next to the arguments.</summary>
    private static (Part?, Part?, string?) Property(SyntaxNode node, SemanticModel model, CancellationToken ct)
    {
        if (MemberAssignment.Of(node, model, ct) is not { Name: "FileName" or "Arguments" } assignment || !assignment.IsOn(StartInfo))
        {
            return default;
        }

        if (assignment.Name == "FileName")
        {
            return (Part.Of(assignment.Value, model, ct), null, "ProcessStartInfo.FileName");
        }

        // A built file name is reported where it is assigned; here only a constant one matters (is it a shell?).
        var fileName = SiblingFileName(assignment, model, ct) is { } sibling ? Part.ConstantOnly(sibling, model, ct) : null;
        return (fileName, Part.Of(assignment.Value, model, ct), "ProcessStartInfo.Arguments");
    }

    /// <summary>The FileName set on the same object: in the same initializer, or as <c>x.FileName = …</c> in the same member.</summary>
    private static ExpressionSyntax? SiblingFileName(MemberAssignment arguments, SemanticModel model, CancellationToken ct)
    {
        if (arguments.Node.Parent is InitializerExpressionSyntax initializer)
        {
            return initializer.Expressions.OfType<AssignmentExpressionSyntax>()
                .FirstOrDefault(a => a.Left is IdentifierNameSyntax { Identifier.ValueText: "FileName" })?.Right;
        }

        if (arguments.Receiver is not ExpressionSyntax receiver
            || arguments.Node.FirstAncestorOrSelf<SyntaxNode>(n => n is MemberDeclarationSyntax or LocalFunctionStatementSyntax) is not { } body)
        {
            return null;
        }

        var target = model.GetSymbolInfo(receiver, ct).Symbol;
        return body.DescendantNodes().OfType<AssignmentExpressionSyntax>()
            .FirstOrDefault(a => a.Left is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "FileName", Expression: var r }
                && (target is not null ? SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(r, ct).Symbol, target) : r.ToString() == receiver.ToString()))?.Right;
    }

    private static bool IsString(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        model.GetTypeInfo(expression, ct).ConvertedType is not { } type || type.SpecialType == SpecialType.System_String || type.TypeKind == TypeKind.Error;

    /// <summary>An expression and, when it is a constant string, its value.</summary>
    private sealed record Part(ExpressionSyntax Value, string? Constant)
    {
        public static Part Of(ExpressionSyntax value, SemanticModel model, CancellationToken ct) =>
            new(value, model.GetConstantValue(value, ct) is { HasValue: true, Value: string s } ? s.Trim() : null);

        /// <summary>The expression only when it is a constant.</summary>
        public static Part? ConstantOnly(ExpressionSyntax value, SemanticModel model, CancellationToken ct) =>
            Of(value, model, ct) is { Constant: not null } part ? part : null;
    }
}
