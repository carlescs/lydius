using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>java.util.Random</c>, <c>ThreadLocalRandom</c>, <c>Math.random()</c> and Commons Lang's
/// <c>RandomStringUtils.random*</c> producing a secret: the value lands in a variable, field or argument named like a
/// token, password, salt, nonce, OTP or key (<see cref="SecretNames"/>), or the call sits in a method named that way
/// (<c>generateResetToken()</c>). They are fine for sampling, shuffling and jitter, so other uses are not reported;
/// neither is <c>SecureRandom</c>.
/// </summary>
[LydiusRule(
    "java/insecure-random",
    FindingKind.Sast,
    "Insecure randomness",
    Severity.Medium,
    "java.util.Random, ThreadLocalRandom, Math.random() or RandomStringUtils used to make tokens, passwords, keys, salts or codes.",
    HelpUri = "https://cwe.mitre.org/data/definitions/338.html",
    Group = "Cryptography",
    IsSecurityHotspot = true)]
public sealed class InsecureRandomRule : IJavaRule
{
    private static readonly HashSet<string> NextMethods = new(StringComparer.Ordinal)
    {
        "nextInt", "nextLong", "nextBytes", "nextDouble", "nextFloat", "nextBoolean", "nextGaussian", "ints", "longs", "doubles",
    };

    /// <summary>Calls the random value passes through on its way to where it is stored.</summary>
    private static readonly HashSet<string> Transparent = new(StringComparer.Ordinal)
    {
        "valueOf", "toString", "toHexString", "format", "append", "substring", "abs", "floor", "round", "ceil", "add", "put", "charAt",
        "encodeToString", "toUpperCase", "toLowerCase", "mapToObj", "collect", "limit", "boxed", "joining", "parseInt", "padStart",
    };

    public IEnumerable<JavaRuleMatch> Analyze(JavaSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var call in tree.Root.Descendants("method_invocation"))
        {
            ct.ThrowIfCancellationRequested();
            if (Source(tree, call) is not { } source)
            {
                continue;
            }

            if (TargetName(call) is { } target && SecretNames.IsSecretName(target)
                || Code.EnclosingMethod(call)?.Field("name") is { } method && SecretNames.IsSecretName(method.Text))
            {
                yield return new JavaRuleMatch(
                    call,
                    $"{source} is predictable: its output can be guessed from a few values, so it must not make tokens, passwords, keys or salts (CWE-338). Use java.security.SecureRandom.");
            }
        }
    }

    /// <summary>The insecure generator a call draws from, or null.</summary>
    private static string? Source(JavaSyntaxTree tree, JavaNode call)
    {
        var method = JavaSyntaxTree.MethodName(call);
        var receiver = JavaSyntaxTree.Receiver(call);
        if (method == "random" && tree.IsType(receiver, "java.lang.Math"))
        {
            return "Math.random()";
        }

        if (method is not null && method.StartsWith("random", StringComparison.Ordinal)
            && (tree.IsType(receiver, "org.apache.commons.lang3.RandomStringUtils") || tree.IsType(receiver, "org.apache.commons.lang.RandomStringUtils")))
        {
            return $"RandomStringUtils.{method}";
        }

        if (method is null || !NextMethods.Contains(method) || receiver is null)
        {
            return null;
        }

        receiver = JavaSyntaxTree.Unwrap(receiver);
        return receiver.Kind switch
        {
            "object_creation_expression" when tree.IsType(receiver.Field("type"), "java.util.Random") => "java.util.Random",
            "method_invocation" when JavaSyntaxTree.MethodName(receiver) == "current" && tree.IsType(JavaSyntaxTree.Receiver(receiver), "java.util.concurrent.ThreadLocalRandom")
                => "ThreadLocalRandom",
            "identifier" or "field_access" when IsRandom(tree, receiver) => "java.util.Random",
            _ => null,
        };
    }

    /// <summary>
    /// A variable or field that only ever holds a <c>new Random(…)</c>. A <c>Random</c> may be a <c>SecureRandom</c>
    /// (its subclass), so one given another value, or none the file shows, is not reported.
    /// </summary>
    private static bool IsRandom(JavaSyntaxTree tree, JavaNode receiver)
    {
        var name = receiver.Kind == "field_access" ? receiver.Field("field") : receiver;
        if (name is null)
        {
            return false;
        }

        var values = Code.Values(name).Select(JavaSyntaxTree.Unwrap).ToList();
        return values.Count > 0 && values.All(v => v.Kind == "object_creation_expression" && tree.IsType(v.Field("type"), "java.util.Random"));
    }

    /// <summary>Where the value goes: the variable, field or call argument it ends up in.</summary>
    private static string? TargetName(JavaNode call)
    {
        var from = call;
        foreach (var current in call.Ancestors())
        {
            if (current.Kind is "expression_statement" or "return_statement" or "block" or "class_body" or "lambda_expression" or "method_declaration")
            {
                return null;
            }

            switch (current.Kind)
            {
                case "variable_declarator":
                    return current.Field("name")?.Text;
                case "assignment_expression":
                    return current.Field("left") is { } left ? Code.AssignedName(left) : null;
                case "method_invocation" when from.Kind == "argument_list" && JavaSyntaxTree.MethodName(current) is { } callee && !Transparent.Contains(callee):
                    return callee;
            }

            from = current;
        }

        return null;
    }
}
