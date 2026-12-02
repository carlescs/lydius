using System.Text;

namespace Lydius.Testing;

/// <summary>
/// Secret-shaped test values, generated at run time so no secret-looking string is ever committed
/// (GitHub push protection and Lydius's own scan would flag them). Prefixes are split ("sk_" + "live_")
/// for the same reason. Seeded, so runs are reproducible.
/// </summary>
internal static class FakeSecrets
{
    private const string Upper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    private const string Alnum = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
    private const string Base64 = Alnum + "+/";

    /// <summary>Placeholder name (as written in fixtures, <c>{{name}}</c>) to a fake value.</summary>
    public static IReadOnlyDictionary<string, string> All { get; } = Create(new Random(4242));

    public static string Get(string name) => All[name];

    /// <summary>Replaces every <c>{{name}}</c> in <paramref name="template"/> with its fake value.</summary>
    public static string Fill(string template)
    {
        foreach (var (name, value) in All)
        {
            template = template.Replace("{{" + name + "}}", value, StringComparison.Ordinal);
        }

        return template;
    }

    private static Dictionary<string, string> Create(Random random)
    {
        string Pick(string alphabet, int length) =>
            string.Concat(Enumerable.Range(0, length).Select(_ => alphabet[random.Next(alphabet.Length)]));

        var key = new StringBuilder();
        for (var i = 0; i < 6; i++)
        {
            key.Append(Pick(Base64, 64)).Append('\n');
        }

        return new Dictionary<string, string>
        {
            ["private-key"] = "-----BEGIN RSA " + "PRIVATE KEY-----\n" + key + "-----END RSA " + "PRIVATE KEY-----",
            ["aws-access-key-id"] = "AK" + "IA" + Pick(Upper, 16),
            ["aws-secret-access-key"] = Pick(Base64, 40),
            ["github-token"] = "gh" + "p_" + Pick(Alnum, 36),
            ["gitlab-token"] = "glp" + "at-" + Pick(Alnum, 20),
            ["stripe-secret-key"] = "sk_" + "live_" + Pick(Alnum, 24),
            ["azure-storage-key"] = Pick(Base64, 86) + "==",
            ["slack-token"] = "xo" + "xb-" + Pick("0123456789", 12) + "-" + Pick(Alnum, 24),
            ["slack-webhook"] = "https://hooks.slack" + ".com/services/T" + Pick(Upper, 9) + "/B" + Pick(Upper, 9) + "/" + Pick(Alnum, 24),
            ["google-api-key"] = "AI" + "za" + Pick(Alnum, 35),
            ["npm-token"] = "np" + "m_" + Pick(Alnum, 36),
            ["jwt"] = "ey" + "J" + Pick(Alnum, 20) + ".ey" + "J" + Pick(Alnum, 40) + "." + Pick(Alnum, 43),
            ["password"] = Pick(Alnum, 20),
        };
    }
}
