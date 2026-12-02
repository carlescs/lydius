using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Lydius.Core.Findings;

/// <summary>
/// Stable identity of a finding across commits:
/// hash of rule id + normalized file path + enclosing symbol + normalized code snippet.
/// Line numbers are deliberately never part of it, so moving code does not create a "new" issue.
/// </summary>
public readonly partial record struct Fingerprint
{
    private Fingerprint(string value) => Value = value;

    /// <summary>Lowercase hex SHA-256.</summary>
    public string Value { get; }

    public static Fingerprint Compute(string ruleId, string filePath, string? enclosingSymbol, string? snippet)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ruleId);
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        var input = string.Join(
            '\n',
            ruleId.Trim(),
            NormalizePath(filePath),
            enclosingSymbol?.Trim() ?? string.Empty,
            NormalizeSnippet(snippet));

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return new Fingerprint(Convert.ToHexStringLower(hash));
    }

    /// <summary>Wraps an existing fingerprint value, e.g. one read from storage.</summary>
    public static Fingerprint Parse(string value)
    {
        if (value is not { Length: 64 } || !value.All(Uri.IsHexDigit))
        {
            throw new FormatException("A fingerprint is a 64-character hex string.");
        }

        return new Fingerprint(value.ToLowerInvariant());
    }

    public override string ToString() => Value;

    internal static string NormalizePath(string path)
    {
        var normalized = path.Trim().Replace('\\', '/');
        while (normalized.StartsWith("./", StringComparison.Ordinal))
        {
            normalized = normalized[2..];
        }

        return normalized.TrimStart('/');
    }

    /// <summary>Collapses all whitespace runs so reformatting does not change the fingerprint.</summary>
    internal static string NormalizeSnippet(string? snippet) =>
        snippet is null ? string.Empty : Whitespace().Replace(snippet, " ").Trim();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
