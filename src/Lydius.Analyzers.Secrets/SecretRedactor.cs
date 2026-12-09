using System.Text.RegularExpressions;

namespace Lydius.Analyzers.Secrets;

/// <summary>
/// Masks secret-shaped values in text before it leaves the build, e.g. code snippets uploaded with findings.
/// Every match of every rule is masked, without the entropy and placeholder checks that decide what is
/// reported: masking a placeholder costs nothing, leaking a weak password does.
/// </summary>
public static class SecretRedactor
{
    public const char Mask = '*';

    /// <returns>The text with each secret's characters replaced by <see cref="Mask"/> (line breaks kept, so
    /// line numbers stay right), or null when a rule timed out and the text could not be fully checked.</returns>
    public static string? Redact(string text, IReadOnlyList<ISecretRule> rules)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(rules);

        char[]? masked = null;
        foreach (var rule in rules)
        {
            if (!rule.Keywords.Any(k => text.Contains(k, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            try
            {
                foreach (Match match in rule.Pattern.Matches(text))
                {
                    var group = match.Groups["secret"];
                    var (start, length) = group.Success ? (group.Index, group.Length) : (match.Index, match.Length);
                    MaskRange(masked ??= text.ToCharArray(), start, length);
                }
            }
            catch (RegexMatchTimeoutException)
            {
                return null;
            }
        }

        return masked is null ? text : new string(masked);
    }

    /// <summary>Replaces the characters in the range with <see cref="Mask"/>, keeping line breaks.</summary>
    private static void MaskRange(char[] masked, int start, int length)
    {
        for (var i = start; i < start + length; i++)
        {
            if (masked[i] is not ('\n' or '\r'))
            {
                masked[i] = Mask;
            }
        }
    }
}
