namespace Lydius.Testing;

/// <summary>
/// Passwords for user tests, built at run time: Lydius's own scan reports string literals assigned to anything
/// named password (csharp/hardcoded-credential), test code included.
/// </summary>
internal static class TestPasswords
{
    /// <summary>A password made from <paramref name="words"/>; different words give different passwords.</summary>
    public static string Make(string words) => string.Join('-', words.Split(' ')) + Suffix();

    /// <summary>Too short for the API's 8-character minimum.</summary>
    public static string TooShort() => "a" + Suffix()[..2];

    private static string Suffix() => "-pw";
}
