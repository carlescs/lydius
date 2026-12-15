using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Commands built from runtime values and run by <c>Runtime.getRuntime().exec</c> or a <c>ProcessBuilder</c>: a
/// command line built as one string (split on spaces by <c>exec</c>, so a value can add arguments), and shells
/// (<c>sh -c</c>, <c>bash -c</c>, <c>cmd /c</c>, <c>powershell -Command</c>) given a script that is not a constant. A
/// program with separate arguments (<c>new ProcessBuilder("git", "checkout", branch)</c>) is not reported: no shell
/// reads the value.
/// </summary>
[LydiusRule(
    "java/command-injection",
    FindingKind.Sast,
    "Command injection",
    Severity.High,
    "Commands built from runtime values, run by Runtime.exec or ProcessBuilder, or shells (sh -c, cmd /c) given a script built at run time.",
    HelpUri = "https://cwe.mitre.org/data/definitions/78.html",
    Group = "Injection")]
public sealed class CommandInjectionRule : IJavaRule
{
    private static readonly HashSet<string> Shells = new(StringComparer.OrdinalIgnoreCase)
    {
        "sh", "bash", "zsh", "ksh", "dash", "/bin/sh", "/bin/bash", "/usr/bin/bash", "/bin/zsh", "cmd", "cmd.exe", "powershell", "powershell.exe", "pwsh",
    };

    private static readonly HashSet<string> ScriptFlags = new(StringComparer.OrdinalIgnoreCase) { "-c", "/c", "/k", "-Command", "-EncodedCommand" };

    public IEnumerable<JavaRuleMatch> Analyze(JavaSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var node in tree.Root.Descendants())
        {
            ct.ThrowIfCancellationRequested();
            var arguments = node.Kind switch
            {
                "method_invocation" when JavaSyntaxTree.MethodName(node) == "exec" && IsRuntime(tree, JavaSyntaxTree.Receiver(node)) => JavaSyntaxTree.Arguments(node),
                "method_invocation" when JavaSyntaxTree.MethodName(node) == "command" && JavaSyntaxTree.Receiver(node) is { } receiver && IsProcessBuilder(tree, receiver)
                    => JavaSyntaxTree.Arguments(node),
                "object_creation_expression" when tree.IsType(node.Field("type"), "java.lang.ProcessBuilder") => JavaSyntaxTree.Arguments(node),
                _ => null,
            };
            if (arguments is null || Problem(arguments) is not { } problem)
            {
                continue;
            }

            yield return new JavaRuleMatch(
                node,
                $"{problem} (CWE-78): a value can add arguments or commands. Run the program directly with each argument as its own string (new ProcessBuilder(\"git\", \"checkout\", branch)), and check values against an allowlist.");
        }
    }

    /// <summary>What is wrong with the command: built as one string, or a shell script built at run time.</summary>
    private static string? Problem(IReadOnlyList<JavaNode> arguments)
    {
        if (arguments is [var single] && Strings.HowBuilt(single) is { } how)
        {
            return $"This command line is built with {how}";
        }

        // exec(new String[] { "sh", "-c", script }), new ProcessBuilder("sh", "-c", script), List.of(…), Arrays.asList(…)
        var parts = arguments is [var only] ? Elements(only) : arguments;
        if (parts.Count >= 3 && JavaSyntaxTree.StringValue(parts[0]) is { } program && Shells.Contains(program)
            && JavaSyntaxTree.StringValue(parts[1]) is { } flag && ScriptFlags.Contains(flag)
            && parts.Skip(2).Any(p => !Strings.IsConstant(p)))
        {
            return $"This runs {program} {flag} with a script that is not a constant";
        }

        return null;
    }

    private static IReadOnlyList<JavaNode> Elements(JavaNode expression)
    {
        expression = JavaSyntaxTree.Unwrap(expression);
        return expression.Kind switch
        {
            "array_creation_expression" => [.. expression.Field("value")?.NamedChildren ?? []],
            "array_initializer" => [.. expression.NamedChildren],
            "method_invocation" when JavaSyntaxTree.MethodName(expression) is "of" or "asList" => JavaSyntaxTree.Arguments(expression),
            "identifier" when Code.Values(expression).FirstOrDefault() is { } value && value.Kind != "identifier" => Elements(value),
            _ => [],
        };
    }

    /// <summary><c>Runtime.getRuntime()</c>, or a variable holding it.</summary>
    private static bool IsRuntime(JavaSyntaxTree tree, JavaNode? receiver)
    {
        if (receiver is null)
        {
            return false;
        }

        receiver = JavaSyntaxTree.Unwrap(receiver);
        return receiver.Kind switch
        {
            "method_invocation" => JavaSyntaxTree.MethodName(receiver) == "getRuntime" && tree.IsType(JavaSyntaxTree.Receiver(receiver), "java.lang.Runtime"),
            "identifier" => tree.IsType(Code.DeclaredType(receiver), "java.lang.Runtime"),
            _ => false,
        };
    }

    private static bool IsProcessBuilder(JavaSyntaxTree tree, JavaNode receiver)
    {
        receiver = JavaSyntaxTree.Unwrap(receiver);
        return receiver.Kind switch
        {
            "object_creation_expression" => tree.IsType(receiver.Field("type"), "java.lang.ProcessBuilder"),
            "identifier" => tree.IsType(Code.DeclaredType(receiver), "java.lang.ProcessBuilder"),
            _ => false,
        };
    }
}
