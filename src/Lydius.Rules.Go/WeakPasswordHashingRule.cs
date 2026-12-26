using System.Text.RegularExpressions;
using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Passwords kept with a fast hash, with a low cost for bcrypt, scrypt or PBKDF2, or with a salt that is always the
/// same.
/// </summary>
[LydiusRule(
    "go/weak-password-hashing",
    FindingKind.Sast,
    "Passwords that are cheap to guess",
    Severity.High,
    "Passwords kept with a fast hash, with a low cost for bcrypt, scrypt or PBKDF2, or with a salt that is always the same.",
    HelpUri = "https://cwe.mitre.org/data/definitions/916.html",
    Group = "Cryptography")]
public sealed partial class WeakPasswordHashingRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        switch (G.Called(node))
        {
            case "crypto/md5.Sum" or "crypto/sha1.Sum" or "crypto/sha256.Sum256" or "crypto/sha512.Sum512" when IsPassword(G.Arg(node, 0)):
                return At(node, "Billions of these hashes are tried in a second (CWE-916). Use bcrypt.GenerateFromPassword or argon2.IDKey.");

            case "golang.org/x/crypto/bcrypt.GenerateFromPassword" when IsLowCost(G.Arg(node, 1)):
                return At(node, "This cost makes guessing cheap (CWE-916). Use bcrypt.DefaultCost or more.");

            case "golang.org/x/crypto/pbkdf2.Key" when G.Args(node) is [_, { } salt, { } iterations, ..]:
                return CheckPbkdf2(node, salt, iterations);

            // crypto/pbkdf2 (Go 1.24) takes the hash first.
            case "crypto/pbkdf2.Key" when G.Args(node) is [_, _, { } salt, { } iterations, ..]:
                return CheckPbkdf2(node, salt, iterations);

            case "golang.org/x/crypto/scrypt.Key" when G.Args(node) is [_, { } salt, { } cost, ..]:
                return CheckScrypt(node, salt, cost);

            case "golang.org/x/crypto/argon2.IDKey" or "golang.org/x/crypto/argon2.Key" when Bytes.IsConstant(G.Arg(node, 1)):
                return At(node, SaltMessage);

            default:
                return null;
        }
    }

    private const string SaltMessage = "All passwords get the same salt, so one table cracks them all (CWE-760). Fill 16 bytes with crypto/rand for each.";

    private static GoRuleMatch? CheckScrypt(GoNode call, GoNode salt, GoNode cost)
    {
        if (Bytes.IsConstant(salt))
        {
            return At(call, SaltMessage);
        }

        return G.Integer(cost) is < 16384 ? At(call, "This cost makes guessing cheap (CWE-916). Use at least 32768 (1<<15).") : null;
    }

    private static GoRuleMatch? CheckPbkdf2(GoNode call, GoNode salt, GoNode iterations)
    {
        if (Bytes.IsConstant(salt))
        {
            return At(call, SaltMessage);
        }

        return G.Integer(iterations) is < 100_000 and var count ? At(call, $"{count} iterations make guessing cheap (CWE-916). Use at least 100,000; OWASP suggests 600,000 with SHA-256.") : null;
    }

    private static bool IsLowCost(GoNode? cost) => G.Integer(cost) is < 10 || cost is not null && cost.Tree.Resolve(cost) == "golang.org/x/crypto/bcrypt.MinCost";

    private static bool IsPassword(GoNode? value) => value is not null && value.Descendants().Append(value).Any(n => n.Kind is "identifier" or "field_identifier" && Password().IsMatch(n.Text));

    [GeneratedRegex("(?i)(?:^|[a-z_])(?:password|passwd|passphrase|pwd)$", RegexOptions.CultureInvariant)]
    private static partial Regex Password();
}
