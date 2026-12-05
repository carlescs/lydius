using Lydius.Analyzers.CSharp.Loading;
using Lydius.Analyzers.CSharp.Rules;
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
        { "csharp/hardcoded-credential", """class C { void M(Options o) { o.ClientSecret =@@ "s3cr3t-value-42"; } } class Options { public string ClientSecret { get; set; } = ""; }""" },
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

        // Command injection
        { "csharp/command-injection", """using System.Diagnostics; class C { void M(string host) { Process.Start("ping", "-c 1 " + host); } }""" },
        { "csharp/command-injection", """using System.Diagnostics; class C { void M(string tool) { Process.Start($"/opt/tools/{tool}"); } }""" },
        { "csharp/command-injection", """using System.Diagnostics; class C { void M(string f) { var p = new ProcessStartInfo { FileName = "/bin/sh", Arguments = $"-c \"cat {f}\"" }; } }""" },
        { "csharp/command-injection", """using System.Diagnostics; class C { void M(string f) { var p = new ProcessStartInfo(); p.FileName = "cmd.exe"; p.Arguments = "/c type " + f; } }""" },
        { "csharp/command-injection", """using System.Diagnostics; class C { object M(string f) => new ProcessStartInfo("git", string.Format("log {0}", f)); }""" },

        // Weak ciphers
        { "csharp/weak-cipher", """using System.Security.Cryptography; class C { object M() => DES.Create(); }""" },
        { "csharp/weak-cipher", """class C { object M() => new System.Security.Cryptography.RC2CryptoServiceProvider(); }""" },
        { "csharp/weak-cipher", """using System.Security.Cryptography; class C { object M() => TripleDES.Create(); }""" },
        { "csharp/weak-cipher", """using System.Security.Cryptography; class C { void M(Aes a) { a.Mode = CipherMode.ECB; } }""" },
        { "csharp/weak-cipher", """using System.Security.Cryptography; class C { byte[] M(Aes a, byte[] b) => a.EncryptEcb(b, PaddingMode.PKCS7); }""" },
        { "csharp/weak-cipher", """using System.Security.Cryptography; class C { object? M() => SymmetricAlgorithm.Create("DES"); }""" },

        // XML external entities
        { "csharp/xxe", """using System.Xml; class C { void M() { var d = new XmlDocument(); d.XmlResolver = new XmlUrlResolver(); } }""" },
        { "csharp/xxe", """using System.Xml; class C { XmlReaderSettings M() => new() { DtdProcessing = DtdProcessing.Parse }; }""" },
        { "csharp/xxe", """using System.Xml; class C { void M(XmlReaderSettings s) { s.XmlResolver = new XmlUrlResolver(); } }""" },

        // Insecure randomness
        { "csharp/insecure-random", """class C { int M() { var resetCode = new System.Random().Next(100000, 999999); return resetCode; } }""" },
        { "csharp/insecure-random", """class C { string GenerateApiKey() { var b = new byte[32]; System.Random.Shared.NextBytes(b); return System.Convert.ToHexString(b); } }""" },
        { "csharp/insecure-random", """class C { readonly System.Random r = new(); string Token => System.Convert.ToBase64String(System.BitConverter.GetBytes(r.NextInt64())); }""" },
        { "csharp/insecure-random", """class C { void M(System.Random r, User u) { u.PasswordSalt = r.Next().ToString(); } } class User { public string PasswordSalt { get; set; } = ""; }""" },

        // JWT validation
        { "csharp/jwt-validation-disabled", """using Microsoft.IdentityModel.Tokens; class C { object M() => new TokenValidationParameters { RequireSignedTokens = false }; }""" },
        { "csharp/jwt-validation-disabled", """using Microsoft.IdentityModel.Tokens; class C { void M(TokenValidationParameters p) { p.ValidateLifetime = false; } }""" },
        { "csharp/jwt-validation-disabled", """using Microsoft.IdentityModel.Tokens; using System.IdentityModel.Tokens.Jwt; class C { object M() => new TokenValidationParameters { SignatureValidator = (token, _) => new JwtSecurityToken(token) }; }""" },

        // Regular expression denial of service
        { "csharp/regex-dos", """using System.Text.RegularExpressions; class C { bool M(string s) => Regex.IsMatch(s, @"^(\w+\s?)*$"); }""" },
        { "csharp/regex-dos", """using System.Text.RegularExpressions; class C { Regex M() => new(@"^(a+)+b"); }""" },
        { "csharp/regex-dos", """using System.Text.RegularExpressions; class C { bool M(string s, string term) => Regex.IsMatch(s, "^" + term + "$"); }""" },
        { "csharp/regex-dos", """using System.Text.RegularExpressions; class C { Regex M(string term) { var pattern = $"(?i){term}"; return new Regex(pattern, RegexOptions.Compiled); } }""" },
        { "csharp/regex-dos", """using System.Text.RegularExpressions; partial class C { [GeneratedRegex(@"(?<word>[a-z]*\d*)+@")] private static partial Regex Words(); }""" },

        // Possible null dereference
        { "csharp/null-dereference", """class C { int M(object o) { var s = o as string; return s.Length; } }""" },
        { "csharp/null-dereference", """class C { string M(System.Collections.Generic.List<string> l) => l.FirstOrDefault(x => x.StartsWith("a")).Trim(); }""" },
        { "csharp/null-dereference", """class C { int M(string? s) { if (s == null) System.Console.WriteLine("missing"); return s.Length; } }""" },
        { "csharp/null-dereference", """class C { char M(System.Collections.Generic.Dictionary<string, string> d) { d.TryGetValue("k", out var v); return v[0]; } }""" },

        // Async void
        { "csharp/async-void", """using System.Threading.Tasks; class C { async void Save() => await Task.Yield(); }""" },
        { "csharp/async-void", """using System.Threading.Tasks; class C { async void Process(string id, int count) => await Task.Yield(); }""" },
        { "csharp/async-void", """using System.Threading.Tasks; class C { void M() { Run(); async void Run() => await Task.Yield(); } }""" },
        { "csharp/async-void", """using System; using System.Threading.Tasks; class C { void M() { Action a = async () => await Task.Yield(); a(); } }""" },
        { "csharp/async-void", """using System.Collections.Generic; using System.Threading.Tasks; class C { void M(List<int> items) => items.ForEach(async x => await Task.Yield()); }""" },
        { "csharp/async-void", """using System; using System.Threading.Tasks; class C { void M() { Action a = async delegate { await Task.Yield(); }; a(); } }""" },
        { "csharp/async-void", """using System; using System.Threading.Tasks; class C { Task M() => Task.Run(new Action(async () => await Task.Yield())); }""" },
        { "csharp/async-void", """using System.Threading.Tasks; class C { void M() { var a = async void () => await Task.Yield(); a(); } }""" },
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

        // Fixed commands, ArgumentList, values of unknown origin, other StartInfo-like types.
        { "csharp/command-injection", """using System.Diagnostics; class C { void M() { Process.Start("git", "status --short"); } }""" },
        { "csharp/command-injection", """using System.Diagnostics; class C { void M(string f) { var p = new ProcessStartInfo("git"); p.ArgumentList.Add("log"); p.ArgumentList.Add(f); } }""" },
        { "csharp/command-injection", """using System.Diagnostics; class C { void M(string args) { Process.Start("git", args); } }""" },
        { "csharp/command-injection", """class C { void M(Upload u, string n) { u.FileName = "uploads/" + n; } } class Upload { public string FileName { get; set; } = ""; }""" },

        // AES in an authenticated or chained mode; other enums named like CipherMode.
        { "csharp/weak-cipher", """using System.Security.Cryptography; class C { object M() => Aes.Create(); }""" },
        { "csharp/weak-cipher", """using System.Security.Cryptography; class C { void M(Aes a) { a.Mode = CipherMode.CBC; } }""" },
        { "csharp/weak-cipher", """enum Mode { ECB } class C { Mode M() => Mode.ECB; }""" },

        // Safe parser settings.
        { "csharp/xxe", """using System.Xml; class C { XmlReaderSettings M() => new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }; }""" },
        { "csharp/xxe", """using System.Xml; class C { void M(XmlDocument d) { d.XmlResolver = null; } }""" },

        // Random for things that are not secrets, and the secure generator.
        { "csharp/insecure-random", """class C { int M(System.Random r) { var delayMs = r.Next(100, 500); return delayMs; } }""" },
        { "csharp/insecure-random", """class C { string CacheKey(System.Random r) => "k" + r.Next(); }""" },
        { "csharp/insecure-random", """class C { int M() { var token = System.Security.Cryptography.RandomNumberGenerator.GetInt32(1000000); return token; } }""" },

        // Issuer and audience checks are left alone; true is the default.
        { "csharp/jwt-validation-disabled", """using Microsoft.IdentityModel.Tokens; class C { object M() => new TokenValidationParameters { ValidateIssuer = false, ValidateAudience = false, ValidateLifetime = true }; }""" },
        { "csharp/jwt-validation-disabled", """class C { void M(Options o) { o.ValidateLifetime = false; } } class Options { public bool ValidateLifetime { get; set; } }""" },

        // Separated repetitions, timeouts, NonBacktracking, escaped values, instance calls.
        { "csharp/regex-dos", """using System.Text.RegularExpressions; class C { bool M(string s) => Regex.IsMatch(s, @"^([a-z0-9]+\.)+[a-z]{2,}$"); }""" },
        { "csharp/regex-dos", """using System.Text.RegularExpressions; class C { bool M(string s) => Regex.IsMatch(s, @"^(a+)+$", RegexOptions.None, System.TimeSpan.FromSeconds(1)); }""" },
        { "csharp/regex-dos", """using System.Text.RegularExpressions; class C { Regex M() => new(@"^(a+)+$", RegexOptions.NonBacktracking | RegexOptions.IgnoreCase); }""" },
        { "csharp/regex-dos", """using System.Text.RegularExpressions; class C { bool M(string s, string term) => Regex.IsMatch(s, "^" + Regex.Escape(term) + "$"); }""" },
        { "csharp/regex-dos", """using System.Text.RegularExpressions; class C { bool M(Regex r, string s) => r.IsMatch(s); }""" },
        { "csharp/regex-dos", """using System.Text.RegularExpressions; partial class C { [GeneratedRegex(@"(a+)+", RegexOptions.None, 1000)] private static partial Regex Slow(); [GeneratedRegex(@"\d{3}-\d{4}")] private static partial Regex Phone(); }""" },

        // Null ruled out, ?. and ??, fields set elsewhere.
        { "csharp/null-dereference", """class C { int M(object o) { if (o is not string s) return 0; return s.Length; } }""" },
        { "csharp/null-dereference", """class C { int M(string? s) => s?.Length ?? 0; }""" },
        { "csharp/null-dereference", """class C { int M(string? s) { if (s == null) throw new System.ArgumentNullException(nameof(s)); return s.Length; } }""" },
        { "csharp/null-dereference", """class C { string? cache; void Load() => cache = "x"; int M() { if (cache == null) Load(); return cache.Length; } }""" },

        // Task-returning async, sync void, event handlers (signature, override, subscription, EventHandler delegate), Func<Task>, unresolved lambdas.
        { "csharp/async-void", """using System.Threading.Tasks; class C { async Task SaveAsync() => await Task.Yield(); async ValueTask RunAsync() => await Task.Yield(); }""" },
        { "csharp/async-void", """class C { void Save() { } }""" },
        { "csharp/async-void", """using System; using System.Threading.Tasks; class C { async void OnClick(object? sender, EventArgs e) => await Task.Yield(); }""" },
        { "csharp/async-void", """using System; using System.Threading.Tasks; class OrderEventArgs : EventArgs { } class C { async void OnOrder(object sender, OrderEventArgs e) => await Task.Yield(); }""" },
        { "csharp/async-void", """using System.Threading.Tasks; class C { async void OnTap(object sender, RoutedEventArgs e) => await Task.Yield(); }""" },
        { "csharp/async-void", """using System.Threading.Tasks; class Base { protected virtual void OnStartup(StartupEventArgs e) { } } class App : Base { protected override async void OnStartup(StartupEventArgs e) => await Task.Yield(); }""" },
        { "csharp/async-void", """using System; using System.Threading.Tasks; class C { public event Action? Changed; void Wire() => Changed += OnChanged; async void OnChanged() => await Task.Yield(); }""" },
        { "csharp/async-void", """using System; using System.Threading.Tasks; class C { public event EventHandler? Clicked; void Wire() => Clicked += async (s, e) => await Task.Yield(); }""" },
        { "csharp/async-void", """using System; using System.Threading.Tasks; class C { EventHandler Make() => async (s, e) => await Task.Yield(); }""" },
        { "csharp/async-void", """using System.Threading.Tasks; class C { Task M() => Task.Run(async () => await Task.Yield()); }""" },
        { "csharp/async-void", """using System; using System.Threading.Tasks; class C { void M() { Func<Task> f = async () => await Task.Yield(); var g = async () => await Task.Yield(); _ = (f, g); } }""" },
        { "csharp/async-void", """using System.Threading.Tasks; class C { void M(UnknownLib lib) => lib.Run(async () => await Task.Yield()); }""" },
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

    [Theory]
    [InlineData("""using System.Diagnostics; class C { void M(string f) { Process.Start("bash", "-c \"ls " + f + "\""); } }""", Severity.High)]
    [InlineData("""using System.Diagnostics; class C { void M(string f) { Process.Start("git", "log " + f); } }""", Severity.Medium)]
    [InlineData("""using System.Diagnostics; class C { void M(string f) { var p = new ProcessStartInfo { FileName = "/usr/bin/git", Arguments = $"log {f}" }; } }""", Severity.Medium)]
    public void Arguments_for_a_shell_are_high_and_for_other_programs_medium(string code, Severity severity) =>
        Assert.Equal(severity, Assert.Single(Analyze(code)).Severity);

    [Theory]
    [InlineData("""using System.Security.Cryptography; class C { object M() => DES.Create(); }""", Severity.High)]
    [InlineData("""using System.Security.Cryptography; class C { object M() => TripleDES.Create(); }""", Severity.Medium)]
    [InlineData("""using System.Security.Cryptography; class C { void M(Aes a) { a.Mode = CipherMode.ECB; } }""", Severity.Medium)]
    [InlineData("""using System.Xml; class C { void M(XmlDocument d) { d.XmlResolver = new XmlUrlResolver(); } }""", Severity.High)]
    [InlineData("""using System.Xml; class C { XmlReaderSettings M() => new() { DtdProcessing = DtdProcessing.Parse }; }""", Severity.Medium)]
    [InlineData("""using Microsoft.IdentityModel.Tokens; class C { object M() => new TokenValidationParameters { RequireSignedTokens = false }; }""", Severity.High)]
    [InlineData("""using Microsoft.IdentityModel.Tokens; class C { object M() => new TokenValidationParameters { RequireExpirationTime = false }; }""", Severity.Medium)]
    public void Severities_follow_the_risk(string code, Severity severity) =>
        Assert.Equal(severity, Assert.Single(Analyze(code)).Severity);

    [Theory]
    [InlineData("GenerateApiKey", true)]
    [InlineData("CSRFToken", true)]
    [InlineData("reset_code", true)]
    [InlineData("sessionId", true)]
    [InlineData("NewSalt", true)]
    [InlineData("cacheKey", false)]
    [InlineData("monkey", false)]
    [InlineData("tokenizer", false)]
    [InlineData("zipCode", false)]
    [InlineData("pivot", false)]
    public void Secret_names_are_matched_by_word(string name, bool expected) =>
        Assert.Equal(expected, InsecureRandomRule.IsSecretName(name));

    [Theory]
    [InlineData(@"(a+)+", "(a+)")]
    [InlineData(@"^(\w+\s?)*$", @"(\w+\s?)")]
    [InlineData(@"((ab)*c?)+", "((ab)*c?)")]
    [InlineData(@"(?:\d+|x)*y", @"(?:\d+|x)")]
    [InlineData(@"(.*){2,}", "(.*)")]
    [InlineData(@"([a-z]+\.)+com", null)]
    [InlineData(@"(\d+)?", null)]
    [InlineData(@"(?=a+)+", null)]
    [InlineData(@"[(a+)+]", null)]
    [InlineData(@"\(a+\)+", null)]
    [InlineData(@"(\p{L}+,)*", null)]
    [InlineData(@"(a+", null)]
    public void Nested_quantifiers_are_found(string pattern, string? expected) =>
        Assert.Equal(expected, RegexPattern.NestedQuantifier(pattern));

    [Fact]
    public void Null_dereferences_are_found_when_the_project_turns_nullable_analysis_off()
    {
        const string Code = """class C { int M(object o) { var s = o as string; return s.Length; } int N(string s) => s.Length; }""";
        var unit = SourceOnlyCompilation.Create([("Code.cs", Code)], TestContext.Current.CancellationToken);
        var compilation = unit.Compilation.WithOptions(((Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions)unit.Compilation.Options)
            .WithNullableContextOptions(Microsoft.CodeAnalysis.NullableContextOptions.Disable));
        var tree = unit.Trees.Single();

        var findings = new CSharpAnalyzer().Analyze("Code.cs", tree.GetRoot(TestContext.Current.CancellationToken), compilation.GetSemanticModel(tree), TestContext.Current.CancellationToken).ToList();

        var finding = Assert.Single(findings);
        Assert.Equal(("csharp/null-dereference", Severity.Low), (finding.RuleId, finding.Severity));
        Assert.Contains("'s' may be null", finding.Message, StringComparison.Ordinal);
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

    [Fact]
    public void Async_void_fingerprints_ignore_the_method_body_and_distinguish_methods()
    {
        var first = Assert.Single(Analyze("""using System.Threading.Tasks; class C { async void Save() { await Task.Yield(); } }"""));
        var edited = Assert.Single(Analyze("""using System.Threading.Tasks; class C { async void Save() { await Task.Delay(1); await Task.Yield(); } }"""));
        var both = Analyze("""using System.Threading.Tasks; class C { async void Save() => await Task.Yield(); async void Load() => await Task.Yield(); }""");

        Assert.Equal(first.Fingerprint, edited.Fingerprint);
        Assert.Equal(2, both.Select(f => f.Fingerprint).Distinct().Count());
    }

    internal static List<Finding> Analyze(string code)
    {
        code = code.Replace("@@", string.Empty, StringComparison.Ordinal);
        var unit = SourceOnlyCompilation.Create([("Code.cs", code)]);
        var tree = unit.Trees.Single();
        return [.. new CSharpAnalyzer().Analyze("Code.cs", tree.GetRoot(), unit.Compilation.GetSemanticModel(tree), TestContext.Current.CancellationToken)];
    }
}
