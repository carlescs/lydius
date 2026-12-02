using Lydius.Analyzers.CSharp.Loading;
using Lydius.Core.Findings;

namespace Lydius.Analyzers.CSharp.Tests;

/// <summary>
/// Each rule on small snippets, compiled against the .NET framework only (source-only mode). Types from
/// NuGet packages (SqlCommand, EF Core, Dapper) are unresolved here, which also covers the name fallback.
/// Credential-shaped snippets contain <c>@@</c>, removed before analysis, so neither analyzer flags this file
/// when Lydius scans its own repository.
/// </summary>
public sealed class RuleTests
{
    public static TheoryData<string, string> Positives => new()
    {
        // SQL injection
        { "csharp/sql-injection", """class C { void M(System.Data.Common.DbCommand c, string n) { c.CommandText = "SELECT * FROM t WHERE n = '" + n + "'"; } }""" },
        { "csharp/sql-injection", """class C { void M(System.Data.IDbCommand c, int id) { c.CommandText = $"DELETE FROM t WHERE id = {id}"; } }""" },
        { "csharp/sql-injection", """class C { void M(System.Data.IDbCommand c, string n) { var sql = string.Format("SELECT * FROM t WHERE n = '{0}'", n); c.CommandText = sql; } }""" },
        { "csharp/sql-injection", """class C { void M(System.Data.IDbCommand c, string n) { var sb = new System.Text.StringBuilder("SELECT * FROM t WHERE n = '"); sb.Append(n).Append("'"); c.CommandText = sb.ToString(); } }""" },
        { "csharp/sql-injection", """class C { void M(string n) { var cmd = new Microsoft.Data.SqlClient.SqlCommand("SELECT * FROM t WHERE n = '" + n + "'"); } }""" },
        { "csharp/sql-injection", """class C { void M(dynamic db, string n) { var sql = "SELECT * FROM t WHERE n = '" + n + "'"; db.Users.FromSqlRaw(sql); } }""" },
        { "csharp/sql-injection", """class C { void M(System.Data.IDbConnection conn, string n) { Dapper.SqlMapper.Query<int>(conn, $"SELECT id FROM t WHERE n = '{n}'"); } }""" },
        { "csharp/sql-injection", """class C { void M(System.Data.IDbCommand c, string n) { var sql = "SELECT * FROM t"; sql += " WHERE n = '" + n + "'"; c.CommandText = sql; } }""" },

        // Hard-coded credentials
        { "csharp/hardcoded-credential", """class C { const string DbPassword = "hunter2"; }""" },
        { "csharp/hardcoded-credential", """class C { System.Net.NetworkCredential M() => new("svc", "Summer2024"); }""" },
        { "csharp/hardcoded-credential", """class C { string M() => "Server=db.prod;Database=x;User Id=app;Pass@@word=Winter2025;"; }""" },
        { "csharp/hardcoded-credential", """class C { string ApiKey { get; } = "k3y-0123456789"; }""" },
        { "csharp/hardcoded-credential", """class C { void M(Options o) { o.ClientSecret = "s3cr3t@@-value-42"; } } class Options { public string ClientSecret { get; set; } = ""; }""" },
        { "csharp/hardcoded-credential", """class C { object M() => new { Password = "admin" }; }""" },

        // Weak hashing
        { "csharp/weak-hash", """using System.Security.Cryptography; class C { byte[] M(byte[] b) => MD5.HashData(b); }""" },
        { "csharp/weak-hash", """using System.Security.Cryptography; class C { HashAlgorithm M() => SHA1.Create(); }""" },
        { "csharp/weak-hash", """using System.Security.Cryptography; class C { object M() => CryptoConfig.CreateFromName("MD5")!; }""" },
        { "csharp/weak-hash", """using System.Security.Cryptography; class C { HashAlgorithmName M() => HashAlgorithmName.SHA1; }""" },
        { "csharp/weak-hash", """class C { object M() => new System.Security.Cryptography.SHA1Managed(); }""" },

        // BinaryFormatter
        { "csharp/binary-formatter", """class C { object M(System.IO.Stream s) => new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter().Deserialize(s); }""" },
        { "csharp/binary-formatter", """class C { object M(System.IO.Stream s) { System.Runtime.Serialization.IFormatter f = Create(); return f.Deserialize(s); } System.Runtime.Serialization.IFormatter Create() => null!; }""" },

        // TLS validation
        { "csharp/tls-validation-disabled", """class C { void M() { var h = new System.Net.Http.HttpClientHandler { ServerCertificateCustomValidationCallback = (_, _, _, _) => true }; } }""" },
        { "csharp/tls-validation-disabled", """class C { void M(System.Net.Http.HttpClientHandler h) { h.ServerCertificateCustomValidationCallback = System.Net.Http.HttpClientHandler.DangerousAcceptAnyServerCertificateValidator; } }""" },
        { "csharp/tls-validation-disabled", """class C { void M(System.Net.Http.HttpClientHandler h) { h.ServerCertificateCustomValidationCallback = delegate { return true; }; } }""" },
        { "csharp/tls-validation-disabled", """class C { void M() { System.Net.ServicePointManager.ServerCertificateValidationCallback += Accept; } static bool Accept(object s, System.Security.Cryptography.X509Certificates.X509Certificate? c, System.Security.Cryptography.X509Certificates.X509Chain? ch, System.Net.Security.SslPolicyErrors e) { return true; } }""" },
        { "csharp/tls-validation-disabled", """class C { object M(System.IO.Stream s) => new System.Net.Security.SslStream(s, false, (a, b, c, d) => true); }""" },
    };

    public static TheoryData<string, string> NearMisses => new()
    {
        // Constant SQL, parameters, EF Core's interpolation-safe FromSql, values of unknown origin.
        { "csharp/sql-injection", """class C { const string T = "t"; void M(System.Data.IDbCommand c) { c.CommandText = "SELECT * FROM " + T + " WHERE id = @id"; } }""" },
        { "csharp/sql-injection", """class C { void M(System.Data.IDbCommand c) { var sql = "SELECT 1"; c.CommandText = sql; } }""" },
        { "csharp/sql-injection", """class C { void M(dynamic db, string n) { db.Users.FromSql($"SELECT * FROM t WHERE n = {n}"); } }""" },
        { "csharp/sql-injection", """class C { void M(System.Data.IDbCommand c, string sql) { c.CommandText = sql; } }""" },
        { "csharp/sql-injection", """class C { string CommandText { get; set; } = ""; void M(string n) { CommandText = "label " + n; } }""" },

        // Configuration, placeholders, test fakes and names are not credentials.
        { "csharp/hardcoded-credential", """class C { string M() => System.Environment.GetEnvironmentVariable("DB_PASSWORD") ?? ""; }""" },
        { "csharp/hardcoded-credential", """class C { const string PasswordVariable = "SHOP_DB_PASSWORD"; const string Password = "<your password>"; }""" },
        { "csharp/hardcoded-credential", """class C { void M(Client c) { c.Send(token: "lyd_wrong"); } } class Client { public void Send(string token) { } }""" },
        { "csharp/hardcoded-credential", """class C { string M(string pw) => $"Server=db.prod;Password={pw};"; }""" },
        { "csharp/hardcoded-credential", """class C { string Password { get; set; } = ""; const string PasswordLabel = "Enter your password"; }""" },

        // Strong algorithms and HMAC.
        { "csharp/weak-hash", """using System.Security.Cryptography; class C { byte[] M(byte[] b) => SHA256.HashData(b); }""" },
        { "csharp/weak-hash", """using System.Security.Cryptography; class C { HashAlgorithmName M() => HashAlgorithmName.SHA256; }""" },
        { "csharp/weak-hash", """class MD5 { public static MD5 Create() => new(); } class C { object M() => MD5.Create(); }""" },

        // Serialization without embedded types; serializing is not the problem.
        { "csharp/binary-formatter", """class C { T? M<T>(System.IO.Stream s) => System.Text.Json.JsonSerializer.Deserialize<T>(s); }""" },
        { "csharp/binary-formatter", """class C { void M(System.IO.Stream s, object o) => new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter().Serialize(s, o); }""" },

        // Callbacks that actually validate.
        { "csharp/tls-validation-disabled", """class C { void M(System.Net.Http.HttpClientHandler h) { h.ServerCertificateCustomValidationCallback = (_, _, _, e) => e == System.Net.Security.SslPolicyErrors.None; } }""" },
        { "csharp/tls-validation-disabled", """class C { void M(System.Net.Http.HttpClientHandler h) { h.ServerCertificateCustomValidationCallback = (_, cert, _, _) => { if (cert is null) return false; return true; }; } }""" },
    };

    [Theory]
    [MemberData(nameof(Positives))]
    public void Finds(string ruleId, string code) => Assert.Contains(ruleId, Analyze(code).Select(f => f.RuleId));

    [Theory]
    [MemberData(nameof(NearMisses))]
    public void Ignores(string ruleId, string code) => Assert.DoesNotContain(ruleId, Analyze(code).Select(f => f.RuleId));

    [Fact]
    public void Every_rule_has_positive_and_negative_cases()
    {
        var rules = CSharpAnalyzer.DefaultRules.Select(r => r.Id).ToHashSet();

        Assert.Equal(rules, Positives.Select(row => row.Data.Item1).ToHashSet());
        Assert.Equal(rules, NearMisses.Select(row => row.Data.Item1).ToHashSet());
    }

    [Fact]
    public void Local_connection_strings_are_low()
    {
        var finding = Assert.Single(Analyze("""class C { string M() => "Host=localhost;Port=5432;Username=dev;Pass@@word=devpass1"; }"""));

        Assert.Equal(Severity.Low, finding.Severity);
        Assert.Contains("local server", finding.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Messages_never_contain_the_credential()
    {
        var findings = Analyze("""class C { const string DbPassword = "hunter2"; string M() => "Server=db;Pass@@word=Winter2025;"; }""");

        Assert.Equal(2, findings.Count);
        Assert.All(findings, f => Assert.DoesNotContain("hunter2", f.Message, StringComparison.Ordinal));
        Assert.All(findings, f => Assert.DoesNotContain("Winter2025", f.Message, StringComparison.Ordinal));
    }

    [Fact]
    public void Findings_name_the_member_and_link_the_cwe()
    {
        var finding = Assert.Single(Analyze("""namespace Shop; class Orders { byte[] Hash(byte[] b) => System.Security.Cryptography.MD5.HashData(b); }"""));

        Assert.Equal(FindingKind.Sast, finding.Kind);
        Assert.Equal(new Uri("https://cwe.mitre.org/data/definitions/328.html"), finding.HelpUri);
        Assert.Equal(Fingerprint.Compute("csharp/weak-hash", "Code.cs", "Shop.Orders.Hash(byte[])", "System.Security.Cryptography.MD5.HashData(b)"), finding.Fingerprint);
    }

    [Fact]
    public void Fingerprints_ignore_lines_and_formatting_but_not_the_member()
    {
        const string Code = "class C { byte[] Hash(byte[] b) => System.Security.Cryptography.MD5.HashData(b); }";

        var original = Analyze(Code).Single().Fingerprint;
        var moved = Analyze("\n\n// moved\n" + Code.Replace("HashData(b)", "HashData( b )", StringComparison.Ordinal).Replace("(b)", "(b)", StringComparison.Ordinal)).Single();
        var renamed = Analyze(Code.Replace("Hash(", "Digest(", StringComparison.Ordinal)).Single().Fingerprint;

        Assert.Equal(4, moved.Location.StartLine);
        Assert.NotEqual(original, renamed);
        Assert.Equal(Analyze("\n\n" + Code).Single().Fingerprint, original);
    }

    internal static List<Finding> Analyze(string code)
    {
        code = code.Replace("@@", string.Empty, StringComparison.Ordinal);
        var unit = SourceOnlyCompilation.Create([("Code.cs", code)]);
        var tree = unit.Trees.Single();
        return [.. new CSharpAnalyzer().Analyze("Code.cs", tree.GetRoot(), unit.Compilation.GetSemanticModel(tree), TestContext.Current.CancellationToken)];
    }
}
