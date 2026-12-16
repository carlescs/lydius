using Lydius.Analyzers.Java;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// String literals used as credentials: assigned to a field or variable called password, secret, apiKey, token…,
/// passed to a setter so named (<c>setPassword("…")</c>), passed as the password of
/// <c>DriverManager.getConnection(url, user, password)</c>, and connection strings with a password. Whether a name and
/// value make a credential is decided by <see cref="CredentialHeuristics"/>, as for C# and TypeScript, after an exception
/// of Java's own: constants naming a setting, parameter or header that holds a credential
/// (<c>JPA_JDBC_PASSWORD = "javax.persistence.jdbc.password"</c>, <c>FORM_PASSWORD = "j_password"</c>), whose value
/// is a dotted, dashed or underscored key with the credential's word as one of its parts.
/// </summary>
[LydiusRule(
    JavaAnalyzer.HardcodedCredentialRuleId,
    FindingKind.Sast,
    "Hardcoded credential",
    Severity.High,
    "String literals in password, secret or token fields, variables and setters, in DriverManager.getConnection, and in connection strings.",
    HelpUri = "https://cwe.mitre.org/data/definitions/798.html",
    Group = "Authentication and sessions")]
public sealed class HardcodedCredentialRule : IJavaRule
{
    public IEnumerable<JavaRuleMatch> Analyze(JavaSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var reported = new HashSet<JavaNode>();
        foreach (var node in tree.Root.Descendants())
        {
            ct.ThrowIfCancellationRequested();
            if (NamedValue(tree, node) is var (name, value) && JavaSyntaxTree.StringValue(value) is { } text
                && (name is null ? text.Length > 0 : CredentialHeuristics.IsCredential(name, text) && !IsKeyName(text)))
            {
                reported.Add(JavaSyntaxTree.Unwrap(value));
                yield return new JavaRuleMatch(node, CredentialHeuristics.Message(name ?? "password"));
            }
        }

        foreach (var literal in tree.Root.Descendants("string_literal"))
        {
            if (!reported.Contains(literal) && JavaSyntaxTree.StringValue(literal) is { } text
                && CredentialHeuristics.ConnectionStringPassword(text) is { } local)
            {
                yield return new JavaRuleMatch(literal, CredentialHeuristics.ConnectionStringMessage(local), local ? Severity.Low : null);
            }
        }
    }

    private static readonly HashSet<string> CredentialWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "password", "passwd", "pwd", "passphrase", "credential", "credentials", "secret", "token", "key", "apikey",
    };

    /// <summary>A setting's, parameter's or header's name (<c>javax.persistence.jdbc.password</c>, <c>j_password</c>), or a flag.</summary>
    internal static bool IsKeyName(string value)
    {
        if (value is "true" or "false")
        {
            return true;
        }

        var parts = value.Split(['.', '-', '_', ':'], StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 1 && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_' or ':') && parts.Any(CredentialWords.Contains);
    }

    /// <summary>
    /// The value <paramref name="node"/> gives something named: a field or variable, an assigned field, a setter's
    /// argument; for <c>DriverManager.getConnection</c>'s password, a null name (any non-empty literal is one).
    /// </summary>
    private static (string? Name, JavaNode Value)? NamedValue(JavaSyntaxTree tree, JavaNode node) => node.Kind switch
    {
        "variable_declarator" when node.Field("name") is { } name && node.Field("value") is { } value => (name.Text, value),
        "assignment_expression" when node.Field("left") is { } left && Code.AssignedName(left) is { } name && node.Field("right") is { } value => (name, value),
        "method_invocation" when JavaSyntaxTree.MethodName(node) is { Length: > 3 } setter && setter.StartsWith("set", StringComparison.Ordinal)
            && JavaSyntaxTree.Arguments(node) is [var value] => (setter[3..], value),
        "method_invocation" when JavaSyntaxTree.MethodName(node) == "getConnection" && tree.IsType(JavaSyntaxTree.Receiver(node), "java.sql.DriverManager")
            && JavaSyntaxTree.Arguments(node) is [_, _, var password] => (null, password),
        _ => null,
    };
}
