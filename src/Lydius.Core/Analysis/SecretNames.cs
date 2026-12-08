using System.Text.RegularExpressions;

namespace Lydius.Core.Analysis;

/// <summary>
/// Whether a name (of a variable, property, function or member) says that it holds a secret: a token, password, salt,
/// nonce, OTP or key. Matched word by word, so <c>cacheKey</c>, <c>monkey</c> and <c>tokenizer</c> are not secrets.
/// Used by the C# and TypeScript insecure-random rules.
/// </summary>
public static partial class SecretNames
{
    /// <summary>A word that names a secret on its own.</summary>
    private static readonly HashSet<string> SecretWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "token", "tokens", "password", "passwords", "passwd", "pwd", "passphrase", "passcode", "secret", "secrets", "salt", "nonce",
        "otp", "totp", "hotp", "csrf", "xsrf", "apikey", "iv",
    };

    /// <summary>Words that name a secret next to another word: an api key, a reset code, a session id.</summary>
    private static readonly Dictionary<string, string[]> QualifiedWords = new(StringComparer.OrdinalIgnoreCase)
    {
        ["key"] = ["api", "secret", "private", "encryption", "signing", "access", "aes", "hmac", "crypto"],
        ["code"] = ["verification", "verify", "reset", "confirmation", "confirm", "activation", "auth", "login", "recovery", "security", "pin", "mfa", "invite"],
        ["id"] = ["session"],
        ["pin"] = [string.Empty],
    };

    public static bool IsSecretName(string name)
    {
        var words = Words(name);
        for (var i = 0; i < words.Count; i++)
        {
            if (SecretWords.Contains(words[i]))
            {
                return true;
            }

            if (QualifiedWords.TryGetValue(words[i], out var qualifiers)
                && (qualifiers.Contains(string.Empty) || (i > 0 && qualifiers.Contains(words[i - 1], StringComparer.OrdinalIgnoreCase))))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary><c>GenerateApiKey</c> → Generate, Api, Key; <c>reset_code</c> → reset, code; <c>CSRFToken</c> → CSRF, Token.</summary>
    private static List<string> Words(string name) => [.. WordPattern().Matches(name).Select(m => m.Value)];

    [GeneratedRegex("[A-Z]+(?![a-z])|[A-Z]?[a-z]+|[0-9]+")]
    private static partial Regex WordPattern();
}
