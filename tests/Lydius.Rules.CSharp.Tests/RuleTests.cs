using Lydius.Analyzers.CSharp;
using Lydius.Analyzers.CSharp.Loading;
using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Rules.CSharp;

namespace Lydius.Rules.CSharp.Tests;

/// <summary>
/// Each rule on small snippets, compiled against the .NET framework only (source-only mode). Types from
/// NuGet packages (SqlCommand, EF Core, Dapper) are unresolved here, which also covers the name fallback.
/// Credential-shaped snippets contain <c>@@</c>, removed before analysis, so neither analyzer flags this file
/// when Lydius scans its own repository.
/// </summary>
public sealed partial class RuleTests
{
    public static TheoryData<string, string> Positives => WithMore(CorePositives, [.. MorePositives, .. Flat(SonarQubePositives)]);

    public static TheoryData<string, string> NearMisses => WithMore(CoreNearMisses, [.. MoreNearMisses, .. Flat(SonarQubeNearMisses)]);

    private static TheoryData<string, string> WithMore(TheoryData<string, string> data, (string RuleId, string Code)[] more)
    {
        foreach (var (ruleId, code) in more)
        {
            data.Add(ruleId, code);
        }

        return data;
    }

    private static IEnumerable<(string RuleId, string Code)> Flat((string Rule, string[] Snippets)[] rules) =>
        rules.SelectMany(r => r.Snippets.Select(code => (r.Rule, code)));

    private static TheoryData<string, string> CorePositives => new()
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

        // Cross-site scripting (CWE-79)
        { "csharp/xss", """using Microsoft.AspNetCore.Http; class C { object M(string name) => Results.Content($"<div>Hello {name}</div>", "text/html"); }""" },
        { "csharp/xss", """using Microsoft.AspNetCore.Mvc; class HomeController : Controller { public object Greet(string name) => Content("<b>" + name + "</b>", "text/html; charset=utf-8"); }""" },
        { "csharp/xss", """using Microsoft.AspNetCore.Mvc.Rendering; class C { object M(IHtmlHelper html, string bio) => html.Raw(bio); }""" },
        { "csharp/xss", """using Microsoft.AspNetCore.Html; class C { object M(string user) => new HtmlString($"<span>{user}</span>"); }""" },
        { "csharp/xss", """using Microsoft.AspNetCore.Components; class C { object M(string raw) => (MarkupString)raw; }""" },
        { "csharp/xss", """using Microsoft.AspNetCore.Http; class C { System.Threading.Tasks.Task M(HttpResponse response, string q) => response.WriteAsync($"<p>Search: {q}</p>"); }""" },

        // CSRF disabled (CWE-352)
        { "csharp/csrf-disabled", """using Microsoft.AspNetCore.Mvc; class AccountController : Controller { [HttpPost, IgnoreAntiforgeryToken] public object Save() => null!; }""" },
        { "csharp/csrf-disabled", """using Microsoft.AspNetCore.Mvc; [IgnoreAntiforgeryToken] class EditModel : Microsoft.AspNetCore.Mvc.RazorPages.PageModel { }""" },
        { "csharp/csrf-disabled", """using Microsoft.AspNetCore.Builder; class C { void M(WebApplication app) => app.MapPost("/hook", () => "ok").DisableAntiforgery(); }""" },

        // Path traversal (CWE-22)
        { "csharp/path-traversal", """using System.IO; using Microsoft.AspNetCore.Mvc; class FilesController : ControllerBase { [HttpGet] public byte[] Get(string name) => File.ReadAllBytes(Path.Combine("/data", name)); }""" },
        { "csharp/path-traversal", """using System.IO; using Microsoft.AspNetCore.Builder; class C { void M(WebApplication app) => app.MapGet("/dl", (string path) => new FileStream("/srv/" + path, FileMode.Open)); }""" },
        { "csharp/path-traversal", """using System.IO; using Microsoft.AspNetCore.Mvc; class DocsController : ControllerBase { public object Download(string file) => PhysicalFile(Path.Combine("/docs", file), "application/pdf"); }""" },
        { "csharp/path-traversal", """using System.IO; using System.IO.Compression; class C { void M(ZipArchiveEntry entry, string dest) => entry.ExtractToFile(Path.Combine(dest, entry.FullName)); }""" },

        // Code injection (CWE-94)
        { "csharp/code-injection", """using Microsoft.CodeAnalysis.CSharp.Scripting; class C { object M(string expr) => CSharpScript.EvaluateAsync($"1 + {expr}"); }""" },
        { "csharp/code-injection", """using System.Data; class C { object M(DataTable t, string filter) => t.Compute("COUNT(Id)", "Name = '" + filter + "'"); }""" },
        { "csharp/code-injection", """using System.CodeDom.Compiler; class C { object M(CodeDomProvider p, CompilerParameters o, string body) => p.CompileAssemblyFromSource(o, $"class Gen {{ void Run() {{ {body} }} }}"); }""" },
        { "csharp/code-injection", """using Microsoft.AspNetCore.Mvc; using Microsoft.CodeAnalysis.CSharp.Scripting; class EvalController : ControllerBase { [HttpPost] public object Run(string code) => CSharpScript.RunAsync(code); }""" },

        // Unrestricted file upload (CWE-434)
        { "csharp/unrestricted-file-upload", """using System.IO; using System.Threading.Tasks; using Microsoft.AspNetCore.Http; class C { async Task M(IFormFile file) { using var s = File.Create(Path.Combine("/uploads", Path.GetFileName(file.FileName))); await file.CopyToAsync(s); } }""" },
        { "csharp/unrestricted-file-upload", """using System; using System.IO; using Microsoft.AspNetCore.Http; class C { void M(IFormFile file) { var ext = Path.GetExtension(file.FileName); using var s = File.Create($"/uploads/{Guid.NewGuid()}{ext}"); file.CopyTo(s); } }""" },
        { "csharp/unrestricted-file-upload", """using System.IO; using System.Web; class C { void M(HttpPostedFileBase file) => file.SaveAs(Path.Combine("/uploads", file.FileName)); }""" },

        // Unbounded stackalloc (CWE-121)
        { "csharp/unbounded-stackalloc", """using System; class C { int M(int n) { Span<byte> b = stackalloc byte[n]; return b.Length; } }""" },
        { "csharp/unbounded-stackalloc", """using System; class C { int M() { Span<byte> b = stackalloc byte[65536]; return b.Length; } }""" },
        { "csharp/unbounded-stackalloc", """using System; class C { int M(int items) { var sum = 0; for (var i = 0; i < items; i++) { Span<char> buf = stackalloc char[32]; sum += buf.Length; } return sum; } }""" },

        // Input validation disabled (CWE-20)
        { "csharp/input-validation-disabled", """using Microsoft.AspNetCore.Mvc; class C { void M(ApiBehaviorOptions o) => o.SuppressModelStateInvalidFilter = true; }""" },
        { "csharp/input-validation-disabled", """using Microsoft.AspNetCore.Mvc; class C { void M(MvcOptions o) => o.ModelValidatorProviders.Clear(); }""" },
        { "csharp/input-validation-disabled", """using System.Web.Mvc; class PostsController : Controller { [ValidateInput(false)] public object Save(string body) => body; }""" },
        { "csharp/input-validation-disabled", """using System.Web.Mvc; class PostDto { [AllowHtml] public string Body { get; set; } = ""; }""" },

        // Permissive CORS (CWE-284)
        { "csharp/permissive-cors", """using Microsoft.AspNetCore.Cors.Infrastructure; class C { void M(CorsPolicyBuilder p) => p.AllowAnyOrigin(); }""" },
        { "csharp/permissive-cors", """using Microsoft.AspNetCore.Cors.Infrastructure; class C { void M(CorsPolicyBuilder p) => p.SetIsOriginAllowed(_ => true).AllowCredentials(); }""" },
        { "csharp/permissive-cors", """using System.Web.Http.Cors; [EnableCors("*", "*", "*")] class ItemsController { }""" },

        // Sensitive data exposure (CWE-200)
        { "csharp/sensitive-data-exposure", """using Microsoft.AspNetCore.Builder; class C { void M(IApplicationBuilder app) => app.UseDeveloperExceptionPage(); }""" },
        { "csharp/sensitive-data-exposure", """using Microsoft.EntityFrameworkCore; class C { void M(DbContextOptionsBuilder b) => b.EnableSensitiveDataLogging(); }""" },
        { "csharp/sensitive-data-exposure", """using Microsoft.AspNetCore.SignalR; class C { void M(HubOptions o) => o.EnableDetailedErrors = true; }""" },

        // Server-side request forgery (CWE-918)
        { "csharp/ssrf", """using System.Net.Http; using System.Threading.Tasks; using Microsoft.AspNetCore.Mvc; class WebhooksController : ControllerBase { [HttpPost] public Task<string> Test(HttpClient http, string targetUrl) => http.GetStringAsync(targetUrl); }""" },
        { "csharp/ssrf", """using System.Net.Http; using Microsoft.AspNetCore.Builder; class C { void M(WebApplication app) => app.MapGet("/fetch", (HttpClient http, string host) => http.GetAsync($"https://{host}/status")); }""" },
        { "csharp/ssrf", """using System.Net.Http; using System.Threading.Tasks; using Microsoft.AspNetCore.Mvc; class ProxyController : ControllerBase { [HttpGet] public Task<HttpResponseMessage> Lookup(HttpClient http, string slug) => http.GetAsync("https://internal.api/items/" + slug); }""" },

        // Open redirects (CWE-601)
        { "csharp/open-redirect", """using Microsoft.AspNetCore.Mvc; class AccountController : Controller { [HttpGet] public IActionResult Login(string returnUrl) => Redirect(returnUrl); }""" },
        { "csharp/open-redirect", """using Microsoft.AspNetCore.Mvc; class AccountController : Controller { [HttpPost] public IActionResult Done() { var next = Request.Query["next"].ToString(); return RedirectPermanent(next); } }""" },
        { "csharp/open-redirect", """using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; class C { void M(WebApplication app) => app.MapGet("/go", (string to) => Results.Redirect(to)); }""" },
        { "csharp/open-redirect", """using Microsoft.AspNetCore.Mvc; class LinksController : ControllerBase { [HttpGet] public void Go(string host) => Response.Redirect($"https://{host}/welcome"); }""" },
        { "csharp/open-redirect", """using Microsoft.AspNetCore.Mvc; class LinksController : ControllerBase { [HttpGet] public IActionResult Go(string path) => new RedirectResult("/" + path); }""" },

        // Endpoints without authorization (CWE-862), in apps that use it
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; class Startup { void Configure(IServiceCollection s) => s.AddAuthorization(); } class AdminController : Controller { public IActionResult DeleteUser(int id) => Ok(); public IActionResult List() => Ok(); }""" },
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; class UsersController : ControllerBase { [Authorize] public IActionResult Get() => Ok(); public IActionResult Delete(int id) => Ok(); }""" },
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; class Startup { void Configure(IServiceCollection s) => s.AddAuthorization(); } class C { void M(WebApplication app) { app.MapGet("/me", () => "me").RequireAuthorization(); app.MapDelete("/users/{id}", (int id) => Results.Ok()); } }""" },
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; class Startup { void Configure(IServiceCollection s) => s.AddAuthorization(); } class C { void M(WebApplication app) { var admin = app.MapGroup("/admin"); admin.MapPost("/reset", () => Results.Ok()); } }""" },
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; using Microsoft.AspNetCore.Mvc.RazorPages; [Authorize] class AccountModel : PageModel { } class SecretsModel : PageModel { public void OnGet() { } }""" },
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; class Startup { void Configure(IServiceCollection s) => s.AddAuthorization(); } static class AdminEndpoints { public static void MapAdmin(this IEndpointRouteBuilder routes) => routes.MapPost("/admin/wipe", () => Results.Ok()); } class P { void M(WebApplication app) => app.MapGroup("/api").MapAdmin(); }""" },

        // Insecure cookies (CWE-1004, CWE-614)
        { "csharp/insecure-cookie", """using Microsoft.AspNetCore.Http; class C { CookieOptions M() => new CookieOptions { HttpOnly = false, Secure = true }; }""" },
        { "csharp/insecure-cookie", """using Microsoft.AspNetCore.Http; class C { void M(CookieOptions o) { o.Secure = false; } }""" },
        { "csharp/insecure-cookie", """using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Authentication.Cookies; class C { void M(CookieAuthenticationOptions o) { o.Cookie.SecurePolicy = CookieSecurePolicy.None; } }""" },
        { "csharp/insecure-cookie", """using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.CookiePolicy; class C { void M(CookiePolicyOptions o) { o.HttpOnly = HttpOnlyPolicy.None; } }""" },
        { "csharp/insecure-cookie", """using Microsoft.AspNetCore.Http; class C { void M(HttpResponse r, string t) => r.Cookies.Append("session_id", t); }""" },
        { "csharp/insecure-cookie", """using Microsoft.AspNetCore.Http; class C { void M(HttpResponse r, string t) => r.Cookies.Append("AuthToken", t, new CookieOptions { HttpOnly = true }); }""" },
        { "csharp/insecure-cookie", """using Microsoft.AspNetCore.Http; class C { void M(HttpResponse r, string t) { var o = new CookieOptions { Secure = true }; r.Cookies.Append("refresh", t, o); } }""" },

        // Insecure JSON type handling (CWE-502)
        { "csharp/type-name-handling", """using Newtonsoft.Json; class C { JsonSerializerSettings S = new() { TypeNameHandling = TypeNameHandling.All }; }""" },
        { "csharp/type-name-handling", """using Newtonsoft.Json; class C { object M(string json) => JsonConvert.DeserializeObject(json, new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.Auto })!; }""" },
        { "csharp/type-name-handling", """using Newtonsoft.Json; class C { void M(JsonSerializer s) { s.TypeNameHandling = TypeNameHandling.Objects; } }""" },
        { "csharp/type-name-handling", """using System.Web.Script.Serialization; class C { object M(string json) => new JavaScriptSerializer(new SimpleTypeResolver()).DeserializeObject(json); }""" },

        // Empty catch blocks (CWE-390)
        { "csharp/empty-catch", """class C { void M() { try { System.IO.File.Delete("x"); } catch { } } }""" },
        { "csharp/empty-catch", """class C { void M() { try { System.IO.File.Delete("x"); } catch (System.IO.IOException) { } } }""" },
        { "csharp/empty-catch", """class C { void M() { try { System.IO.File.Delete("x"); } catch (System.Exception ex) when (ex is not System.OutOfMemoryException) { } } }""" },

        // Request size limit disabled (CWE-770)
        { "csharp/request-size-limit-disabled", """using Microsoft.AspNetCore.Mvc; class UploadController : ControllerBase { [DisableRequestSizeLimit] public object Post() => null!; }""" },
        { "csharp/request-size-limit-disabled", """using Microsoft.AspNetCore.Server.Kestrel.Core; class C { void M(KestrelServerLimits l) => l.MaxRequestBodySize = null; }""" },
        { "csharp/request-size-limit-disabled", """using Microsoft.AspNetCore.Http.Features; class C { void M(FormOptions o) => o.MultipartBodyLengthLimit = long.MaxValue; }""" },
        { "csharp/request-size-limit-disabled", """using Microsoft.AspNetCore.Mvc; class UploadController : ControllerBase { [RequestSizeLimit(long.MaxValue)] public object Post() => null!; }""" },

        // Cyclomatic complexity: 16 paths, above the default maximum of 15.
        { "csharp/cyclomatic-complexity", "class C { int M(int a) { " + string.Concat(Enumerable.Repeat("if (a > 0) a++; ", 15)) + "return a; } }" },
        { "csharp/cyclomatic-complexity", "class C { C(int a) { " + string.Concat(Enumerable.Repeat("if (a > 0 && a < 9) a++; ", 8)) + "} }" },

        // Cognitive complexity: six nested ifs score 1 + 2 + ... + 6 = 21, above the default maximum of 15.
        { "csharp/cognitive-complexity", "class C { void M(bool a) { " + string.Concat(Enumerable.Repeat("if (a) { ", 6)) + new string('}', 6) + " } }" },
        { "csharp/cognitive-complexity", "class C { int M(int a) { " + string.Concat(Enumerable.Repeat("if (a > 0) a++; ", 16)) + "return a; } }" },

        // Nested ternary expressions.
        { "csharp/nested-ternary", """class C { int M(bool a, bool b) => a ? (b ? 1 : 2) : 3; }""" },
        { "csharp/nested-ternary", """class C { int M(bool a, bool b) => a ? 1 : b ? 2 : 3; }""" },
        { "csharp/nested-ternary", """class C { int M(bool a, bool b, bool c) => (a ? b : c) ? 1 : 2; }""" },
        { "csharp/nested-ternary", """class C { int M(bool a, bool b) => a ? F(b ? 1 : 2) : 3; int F(int x) => x; }""" },

        // Blocking on async code
        { "csharp/sync-over-async", """using System.Threading.Tasks; class C { int M(Task<int> t) => t.Result; }""" },
        { "csharp/sync-over-async", """using System.Threading.Tasks; class C { void M(Task t) { t.Wait(); } }""" },
        { "csharp/sync-over-async", """using System.Threading.Tasks; class C { string M(System.Net.Http.HttpClient c) => c.GetStringAsync("https://example.org").GetAwaiter().GetResult(); }""" },
        { "csharp/sync-over-async", """using System.Threading.Tasks; class C { void M(Task a, Task b) { Task.WaitAll(a, b); } }""" },
        { "csharp/sync-over-async", """using System.Threading.Tasks; class C { async Task<int> M(Task<int> t) { await Task.Yield(); return t.ConfigureAwait(false).GetAwaiter().GetResult(); } }""" },
        { "csharp/sync-over-async", """using System.Threading.Tasks; class C { async Task M() { System.Threading.Thread.Sleep(100); await Task.Yield(); } }""" },
        { "csharp/sync-over-async", """using System.Threading.Tasks; class C { int M(ValueTask<int> t) => t.Result; }""" },

        // Unobserved tasks
        { "csharp/unobserved-task", """using System.Threading.Tasks; class C { Task SaveAsync() => Task.CompletedTask; void M() { SaveAsync(); } }""" },
        { "csharp/unobserved-task", """using System.Threading.Tasks; class C { void M() { Task.Run(() => System.Console.WriteLine("x")); } }""" },
        { "csharp/unobserved-task", """using System.Threading.Tasks; class C { void M(System.IO.Stream s, byte[] b) { s.WriteAsync(b); } }""" },
        { "csharp/unobserved-task", """using System.Threading.Tasks; class C { void M(System.Threading.SemaphoreSlim s) { s.WaitAsync().ConfigureAwait(false); } }""" },
        { "csharp/unobserved-task", """using System.Threading.Tasks; class C { void M(System.IO.Stream? s) { s?.FlushAsync(); } }""" },
        { "csharp/unobserved-task", """using System.Threading.Tasks; class C { Task SaveAsync() => Task.CompletedTask; void Start() => SaveAsync(); }""" },
        { "csharp/unobserved-task", """using System.Threading.Tasks; class C { Task SaveAsync() => Task.CompletedTask; System.Action M() => () => SaveAsync(); }""" },

        // Undisposed objects
        { "csharp/undisposed-local", """class C { string M(string p) { var reader = new System.IO.StreamReader(p); return reader.ReadToEnd(); } }""" },
        { "csharp/undisposed-local", """class C { string M(string p) => new System.IO.StreamReader(p).ReadToEnd(); }""" },
        { "csharp/undisposed-local", """class C { long M(string p) { var s = System.IO.File.OpenRead(p); return s.Length; } }""" },
        { "csharp/undisposed-local", """class C { void M() { new System.Threading.Timer(_ => { }, null, 0, 1000); } }""" },
        { "csharp/undisposed-local", """class C { async System.Threading.Tasks.Task<string> M() { var client = new System.Net.Http.HttpClient(); return await client.GetStringAsync("https://example.org"); } }""" },
        { "csharp/undisposed-local", """class C { System.Threading.CancellationToken M() => new System.Threading.CancellationTokenSource(1000).Token; }""" },

        // Undisposed fields
        { "csharp/undisposed-field", """class C { private readonly System.Net.Http.HttpClient client = new(); string Get() => client.GetStringAsync("https://example.org").Result; }""" },
        { "csharp/undisposed-field", """class C : System.IDisposable { private readonly System.Threading.Timer timer; private readonly System.IO.Stream log; C(string p) { timer = new System.Threading.Timer(_ => { }); log = System.IO.File.OpenWrite(p); } public void Dispose() => timer.Dispose(); }""" },
        { "csharp/undisposed-field", """class C { System.Threading.ReaderWriterLockSlim Lock { get; } = new(); }""" },
        { "csharp/undisposed-field", """class C : System.IAsyncDisposable { private System.IO.FileStream? s; void Open(string p) { this.s = new System.IO.FileStream(p, System.IO.FileMode.Open); } public System.Threading.Tasks.ValueTask DisposeAsync() => default; }""" },

        // Disposed objects returned
        { "csharp/disposed-object-returned", """class C { System.IO.Stream M(string p) { using var s = System.IO.File.OpenRead(p); return s; } }""" },
        { "csharp/disposed-object-returned", """class C { System.IO.StreamReader M(string p) { using (var s = System.IO.File.OpenRead(p)) { return new System.IO.StreamReader(s); } } }""" },
        { "csharp/disposed-object-returned", """class C { System.Net.Http.HttpClient M() { using var h = new System.Net.Http.HttpClientHandler(); return new System.Net.Http.HttpClient(h); } }""" },
        { "csharp/disposed-object-returned", """class C { System.IO.Stream? M(System.IO.Stream s, bool ok) { using (s) { return ok ? s : null; } } }""" },
        { "csharp/disposed-object-returned", """class C { System.IO.Stream M(string p) { using System.IO.Stream? s = System.IO.File.OpenRead(p); return (System.IO.Stream)s!; } }""" },

        // Tasks that outlive their using
        { "csharp/task-outlives-using", """using System.Threading.Tasks; class C { Task<string> M(string u) { using var client = new System.Net.Http.HttpClient(); return client.GetStringAsync(u); } }""" },
        { "csharp/task-outlives-using", """using System.Threading.Tasks; class C { Task M(System.IO.Stream to, string p) { using (var from = System.IO.File.OpenRead(p)) { return from.CopyToAsync(to); } } }""" },
        { "csharp/task-outlives-using", """using System.Threading.Tasks; class C { Task<string> M(System.Net.Http.HttpClient c, string u) { using var cts = new System.Threading.CancellationTokenSource(5000); return c.GetStringAsync(u, cts.Token); } }""" },
        { "csharp/task-outlives-using", """using System.Threading.Tasks; class C { Task<string> M(string p) { using var r = new System.IO.StreamReader(p); return Task.Run(() => r.ReadToEnd()); } }""" },
        { "csharp/task-outlives-using", """using System.Threading.Tasks; class C { Task<string> M(object o, string u) { using var client = new System.Net.Http.HttpClient(); return ((System.Net.Http.HttpClient)client).GetStringAsync(u); } }""" },
        { "csharp/task-outlives-using", """using System.Threading.Tasks; class C { Task M(System.IO.Stream? s) { using (s) { return s?.FlushAsync()!; } } }""" },
        { "csharp/task-outlives-using", """using System.Threading.Tasks; class C { Task M(string p) { using var s = System.IO.File.OpenRead(p); return Copy(new System.IO.BufferedStream(s)); } static Task Copy(System.IO.Stream s) => Task.CompletedTask; } """ },

        // Use after dispose
        { "csharp/use-after-dispose", """class C { string M(string p) { var r = new System.IO.StreamReader(p); r.Dispose(); return r.ReadToEnd(); } }""" },
        { "csharp/use-after-dispose", """class C { void M(System.IO.Stream s) { using (s) { s.WriteByte(1); } s.Flush(); } }""" },
        { "csharp/use-after-dispose", """using System.Threading.Tasks; class C { async Task M(System.IO.Stream s) { await s.DisposeAsync().ConfigureAwait(false); await s.FlushAsync(); } }""" },
        { "csharp/use-after-dispose", """class C { void M(System.Threading.CancellationTokenSource? cts) { cts?.Dispose(); cts?.Cancel(); } }""" },
        { "csharp/use-after-dispose", """class C { void M(System.IO.Stream s, int k) { switch (k) { case 1: s.Dispose(); s.Flush(); break; } } }""" },

        // Dispose overrides that skip the base class
        { "csharp/missing-base-dispose", """class B : System.IDisposable { protected virtual void Dispose(bool d) { System.Console.WriteLine(d); } public void Dispose() => Dispose(true); } class D : B { protected override void Dispose(bool d) { System.Console.WriteLine("D"); } }""" },
        { "csharp/missing-base-dispose", """class S : System.IO.MemoryStream { protected override void Dispose(bool disposing) { } }""" },
        { "csharp/missing-base-dispose", """class S : System.IO.MemoryStream { public override System.Threading.Tasks.ValueTask DisposeAsync() => default; }""" },

        // Dispose methods that leave the finalizer on
        { "csharp/missing-suppress-finalize", """class C : System.IDisposable { ~C() { Release(); } void Release() { } public void Dispose() { Release(); } }""" },
        { "csharp/missing-suppress-finalize", """class B { ~B() { } } class C : B, System.IDisposable { public void Dispose() { } }""" },
        { "csharp/missing-suppress-finalize", """class C : System.IDisposable { ~C() => Dispose(false); protected virtual void Dispose(bool d) { } public void Dispose() => Dispose(true); }""" },

        // Unfinished-work comments (CWE-546); "@@" keeps the repository's own scan from reporting these lines
        { "csharp/todo-comment", "namespace N; class C { void M() { } // TO@@DO: handle retries\n}" },
        { "csharp/todo-comment", "namespace N; class C {\n    // FIX@@ME\n    void M() { }\n}" },
        { "csharp/todo-comment", """namespace N; class C { /* HA@@CK(ana) until the API is fixed */ int M() => 1; }""" },
        { "csharp/todo-comment", "namespace N; class C {\n    /*\n     * Retries.\n     * TO@@DO: back off\n     */\n    void M() { }\n}" },

        // Types outside a namespace
        { "csharp/missing-namespace", """class C { }""" },
        { "csharp/missing-namespace", """public record Point(int X, int Y);""" },
        { "csharp/missing-namespace", """enum Color { Red }""" },
        { "csharp/missing-namespace", """delegate void Handler(); namespace N { class C { } }""" },
        { "csharp/missing-namespace", """class Program { static void Main() { } }""" },

        // Prefer async methods when available
        { "csharp/prefer-async", """using System.IO; using System.Threading.Tasks; class C { async Task<string> M(string p) { await Task.Yield(); return File.ReadAllText(p); } }""" },
        { "csharp/prefer-async", """using System.IO; using System.Threading.Tasks; class C { async Task<int> M(Stream s, byte[] buf) { await Task.Yield(); return s.Read(buf, 0, buf.Length); } }""" },
        { "csharp/prefer-async", """using System.IO; using System.Threading.Tasks; class C { async Task<string> M(StreamReader r) { await Task.Yield(); return r.ReadToEnd(); } }""" },
        { "csharp/prefer-async", """using System.Threading; using System.Threading.Tasks; class C { async Task M(SemaphoreSlim gate) { await Task.Yield(); gate.Wait(); } }""" },
        { "csharp/prefer-async", """using System; using System.IO; using System.Threading.Tasks; class C { Task M(string p) { Func<Task<string>> f = async () => { await Task.Yield(); return File.ReadAllText(p); }; return f(); } }""" },

        // Locking on this
        { "csharp/lock-on-this", """class C { int n; void M() { lock (this) { n++; } } }""" },
        { "csharp/lock-on-this", """class C { int n; void M() { lock ((object)this) { n++; } } }""" },
        { "csharp/lock-on-this", """using System.Threading; class C { void M() { Monitor.Enter(this); try { } finally { Monitor.Exit(this); } } }""" },
        { "csharp/lock-on-this", """class C { bool M() { var taken = false; System.Threading.Monitor.TryEnter(this, 100, ref taken); return taken; } }""" },
        { "csharp/lock-on-this", """class C { int n; void M() { lock ((this)) { n++; } } }""" },
        { "csharp/lock-on-this", """class C { int n; void M() { lock (this as object) { n++; } } }""" },
        { "csharp/lock-on-this", """using System.Threading; class C { void M() { Monitor.Enter(this, Missing.Timeout); } }""" },
        { "csharp/lock-on-this", """class C { void M() { System.Threading.Monitor.TryEnter(this, Missing.Timeout); } }""" },

        // Architecture: high efferent coupling and low cohesion (LCOM4)
        { "csharp/high-coupling", """namespace N { class T1{} class T2{} class T3{} class T4{} class T5{} class T6{} class T7{} class T8{} class T9{} class T10{} class T11{} class T12{} class T13{} class T14{} class T15{} class T16{} class T17{} class T18{} class T19{} class T20{} class T21{} class T22{} class T23{} class T24{} class T25{} class T26{} class C { T1? a; T2? b; T3? c; T4? d; T5? e; T6? f; T7? g; T8? h; T9? i; T10? j; T11? k; T12? l; T13? m; T14? n; T15? o; T16? p; T17? q; T18? r; T19? s; T20? t; T21? u; T22? v; T23? w; T24? x; T25? y; T26? z; } }""" },
        { "csharp/low-cohesion", """namespace N { class C { int _a; int _b; int GetA() => _a; int GetB() => _b; } }""" },
        { "csharp/low-cohesion", """namespace N { class C(int a, int b) { int GetA() => a; int GetB() => b; } }""" },
        { "csharp/low-cohesion", """namespace N { record R(int X, int Y) { int Twice() => X * 2; int Half() => Y / 2; } }""" },
    };

    private static TheoryData<string, string> CoreNearMisses => new()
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

        // Constant HTML, HTML-encoded values, plain-text Content, non-HTML primitives, unrelated Raw methods.
        { "csharp/xss", """using Microsoft.AspNetCore.Mvc.Rendering; class C { object M(IHtmlHelper html) => html.Raw("<strong>Note</strong>"); }""" },
        { "csharp/xss", """using System.Net; using Microsoft.AspNetCore.Http; class C { object M(string name) => Results.Content($"<h1>{WebUtility.HtmlEncode(name)}</h1>", "text/html"); }""" },
        { "csharp/xss", """using Microsoft.AspNetCore.Http; class C { object M(string name) => Results.Content($"Hello {name}", "text/plain"); }""" },
        { "csharp/xss", """using Microsoft.AspNetCore.Http; class C { object M(int count) => Results.Content($"<p>{count}</p>", "text/html"); }""" },
        { "csharp/xss", """class Parser { public string Raw(string s) => s; } class C { string M(Parser p, string s) => p.Raw(s); }""" },

        // Safe GET endpoints and unrelated methods.
        { "csharp/csrf-disabled", """using Microsoft.AspNetCore.Mvc; class AccountController : Controller { [HttpGet, IgnoreAntiforgeryToken] public object Status() => null!; }""" },
        { "csharp/csrf-disabled", """using Microsoft.AspNetCore.Builder; class C { void M(WebApplication app) => app.MapGet("/ping", () => "ok").DisableAntiforgery(); }""" },
        { "csharp/csrf-disabled", """class CustomEndpoint { public void DisableAntiforgery() { } } class C { void M(CustomEndpoint e) => e.DisableAntiforgery(); }""" },

        // Non-HTTP file utilities, Path.GetFileName, and GetFullPath + StartsWith canonicalization.
        { "csharp/path-traversal", """using System.IO; class CliTool { public string Read(string path) => File.ReadAllText(path); }""" },
        { "csharp/path-traversal", """using System.IO; using Microsoft.AspNetCore.Mvc; class FilesController : ControllerBase { [HttpGet] public byte[] Get(string name) => File.ReadAllBytes(Path.Combine("/data", Path.GetFileName(name))); }""" },
        { "csharp/path-traversal", """using System; using System.IO; using Microsoft.AspNetCore.Mvc; class FilesController : ControllerBase { [HttpGet] public byte[]? Get(string name) { var full = Path.GetFullPath(Path.Combine("/data", name)); if (!full.StartsWith("/data/", StringComparison.Ordinal)) return null; return File.ReadAllBytes(full); } }""" },
        { "csharp/path-traversal", """using System; using System.IO; using System.IO.Compression; class C { void M(ZipArchiveEntry entry, string dest) { var full = Path.GetFullPath(Path.Combine(dest, entry.FullName)); if (!full.StartsWith(dest + Path.DirectorySeparatorChar, StringComparison.Ordinal)) return; entry.ExtractToFile(full); } }""" },

        // Constant expressions, Roslyn AST parsing (not execution), unrelated Compute methods.
        { "csharp/code-injection", """using System.Data; class C { object M(DataTable t) => t.Compute("SUM(Total)", "Active = true"); }""" },
        { "csharp/code-injection", """using Microsoft.CodeAnalysis.CSharp.Scripting; class C { object M() => CSharpScript.EvaluateAsync("1 + 2"); }""" },
        { "csharp/code-injection", """class Calculator { public int Compute(string s) => s.Length; } class C { int M(Calculator c, string x) => c.Compute("a" + x); }""" },

        // Extension allowlists, generated file names without client FileName, in-memory copies.
        { "csharp/unrestricted-file-upload", """using System; using System.IO; using System.Linq; using System.Threading.Tasks; using Microsoft.AspNetCore.Http; class C { static readonly string[] Allowed = [".png", ".jpg"]; async Task M(IFormFile file) { var ext = Path.GetExtension(file.FileName); if (!Allowed.Contains(ext)) return; using var s = File.Create($"/uploads/{Guid.NewGuid()}{ext}"); await file.CopyToAsync(s); } }""" },
        { "csharp/unrestricted-file-upload", """using System; using System.IO; using System.Threading.Tasks; using Microsoft.AspNetCore.Http; class C { async Task M(IFormFile file) { using var s = File.Create($"/uploads/{Guid.NewGuid()}.bin"); await file.CopyToAsync(s); } }""" },
        { "csharp/unrestricted-file-upload", """using System.IO; using System.Threading.Tasks; using Microsoft.AspNetCore.Http; class C { async Task M(IFormFile file) { using var ms = new MemoryStream(); await file.CopyToAsync(ms); } }""" },

        // Small constant stackalloc, initializer list, Math.Min, ternary and guard bounds.
        { "csharp/unbounded-stackalloc", """using System; class C { int M() { Span<byte> b = stackalloc byte[256]; Span<int> v = stackalloc[] { 1, 2, 3 }; return b.Length + v.Length; } }""" },
        { "csharp/unbounded-stackalloc", """using System; class C { int M(int n) { Span<byte> b = stackalloc byte[Math.Min(n, 512)]; return b.Length; } }""" },
        { "csharp/unbounded-stackalloc", """using System; class C { int M(int n) { Span<byte> b = n <= 256 ? stackalloc byte[n] : new byte[n]; return b.Length; } }""" },
        { "csharp/unbounded-stackalloc", """using System; class C { int M(int n) { if (n > 256) throw new ArgumentOutOfRangeException(nameof(n)); Span<byte> b = stackalloc byte[n]; return b.Length; } }""" },

        // Validation kept enabled, or unrelated options types.
        { "csharp/input-validation-disabled", """using Microsoft.AspNetCore.Mvc; class C { void M(ApiBehaviorOptions o) => o.SuppressModelStateInvalidFilter = false; }""" },
        { "csharp/input-validation-disabled", """using System.Web.Mvc; class PostsController : Controller { [ValidateInput(true)] public object Save(string body) => body; }""" },
        { "csharp/input-validation-disabled", """class CustomOptions { public bool SuppressModelStateInvalidFilter { get; set; } } class C { void M(CustomOptions o) => o.SuppressModelStateInvalidFilter = true; }""" },

        // Explicit origins, real origin predicates, unrelated AllowAnyOrigin methods.
        { "csharp/permissive-cors", """using Microsoft.AspNetCore.Cors.Infrastructure; class C { void M(CorsPolicyBuilder p) => p.WithOrigins("https://app.example.com").AllowCredentials(); }""" },
        { "csharp/permissive-cors", """using System; using Microsoft.AspNetCore.Cors.Infrastructure; class C { void M(CorsPolicyBuilder p) => p.SetIsOriginAllowed(o => Uri.TryCreate(o, UriKind.Absolute, out var u) && u.Host == "app.example.com"); }""" },
        { "csharp/permissive-cors", """class CustomPolicy { public void AllowAnyOrigin() { } } class C { void M(CustomPolicy p) => p.AllowAnyOrigin(); }""" },

        // Guarded by IsDevelopment / IsEnvironment / Debugger.IsAttached, or passed false / env.IsDevelopment().
        { "csharp/sensitive-data-exposure", """using Microsoft.AspNetCore.Builder; using Microsoft.Extensions.Hosting; class C { void M(WebApplication app) { if (app.Environment.IsDevelopment()) app.UseDeveloperExceptionPage(); } }""" },
        { "csharp/sensitive-data-exposure", """using Microsoft.EntityFrameworkCore; class C { void M(DbContextOptionsBuilder b, bool dev) { b.EnableSensitiveDataLogging(false); } }""" },
        { "csharp/sensitive-data-exposure", """using Microsoft.EntityFrameworkCore; using Microsoft.Extensions.Hosting; class C { void M(DbContextOptionsBuilder b, IHostEnvironment env) => b.EnableSensitiveDataLogging(env.IsDevelopment()); }""" },

        // Non-HTTP client code, constant URLs, safe int/Guid segments, escaped segments, host allowlist checks.
        { "csharp/ssrf", """using System.Net.Http; using System.Threading.Tasks; class ApiClient { public Task<string> Fetch(HttpClient http, string url) => http.GetStringAsync(url); }""" },
        { "csharp/ssrf", """using System; using System.Net.Http; using System.Threading.Tasks; using Microsoft.AspNetCore.Mvc; class OrdersController : ControllerBase { [HttpGet] public Task<string> Get(HttpClient http, Guid id, string tag) => http.GetStringAsync($"https://orders.internal/{id}?tag={Uri.EscapeDataString(tag)}"); }""" },
        { "csharp/ssrf", """using System; using System.Net.Http; using System.Threading.Tasks; using Microsoft.AspNetCore.Mvc; class WebhooksController : ControllerBase { [HttpPost] public async Task<string> Send(HttpClient http, string url) { var uri = new Uri(url); if (uri.Host != "hooks.example.com") return ""; return await http.GetStringAsync(uri); } }""" },

        // Fixed targets, LocalRedirect, IsLocalUrl and host checks, code outside handlers
        { "csharp/open-redirect", """using Microsoft.AspNetCore.Mvc; class AccountController : Controller { [HttpGet] public IActionResult Login(string returnUrl) => LocalRedirect(returnUrl); }""" },
        { "csharp/open-redirect", """using Microsoft.AspNetCore.Mvc; class AccountController : Controller { [HttpGet] public IActionResult Login(string returnUrl) => Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : Redirect("/"); }""" },
        { "csharp/open-redirect", """using Microsoft.AspNetCore.Mvc; class AccountController : Controller { [HttpGet] public IActionResult Login(string returnUrl) { if (!Url.IsLocalUrl(returnUrl)) return BadRequest(); return Redirect(returnUrl); } }""" },
        { "csharp/open-redirect", """using System; using Microsoft.AspNetCore.Mvc; class LinksController : Controller { [HttpGet] public IActionResult Go(string url) { var uri = new Uri(url); if (uri.Host != "docs.example.com") return BadRequest(); return Redirect(url); } }""" },
        { "csharp/open-redirect", """using Microsoft.AspNetCore.Mvc; class OrdersController : Controller { [HttpGet] public IActionResult Show(string id) => Redirect("/orders/" + id); }""" },
        { "csharp/open-redirect", """using Microsoft.AspNetCore.Mvc; class OrdersController : Controller { [HttpGet] public IActionResult Show(string id) => Redirect($"https://shop.example.com/orders/{id}"); }""" },
        { "csharp/open-redirect", """using Microsoft.AspNetCore.Mvc; class OrdersController : Controller { [HttpGet] public IActionResult Show(int id) => Redirect("https://shop.example.com/" + id); }""" },
        { "csharp/open-redirect", """class Navigator { public void Redirect(string url) { } void M(string url) => Redirect(url); }""" },
        { "csharp/open-redirect", """using Microsoft.AspNetCore.Mvc; class HomeController : Controller { [HttpGet] public IActionResult Index() => Redirect("/dashboard"); }""" },

        // Protected by default (fallback policy, global filter, conventions), explicit attributes and conventions, apps without authorization
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; class Startup { void Configure(IServiceCollection s) => s.AddAuthorization(o => o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build()); } class AdminController : Controller { public IActionResult DeleteUser(int id) => Ok(); } class C { void M(WebApplication app) => app.MapDelete("/users/{id}", (int id) => Results.Ok()); }""" },
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; class Startup { void Configure(IServiceCollection s) => s.AddAuthorizationBuilder().SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build()); } class C { void M(WebApplication app) => app.MapDelete("/users/{id}", (int id) => Results.Ok()); }""" },
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; using Microsoft.AspNetCore.Mvc.Authorization; class Startup { void Configure(IServiceCollection s) { s.AddAuthentication(); s.AddControllers(o => o.Filters.Add(new AuthorizeFilter())); } } class AdminController : Controller { public IActionResult DeleteUser(int id) => Ok(); }""" },
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; class Startup { void Configure(IServiceCollection s) => s.AddAuthorization(); } class P { void M(WebApplication app) => app.MapControllers().RequireAuthorization(); } class AdminController : Controller { public IActionResult DeleteUser(int id) => Ok(); }""" },
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; [Authorize(Roles = "Admin")] class AdminController : Controller { public IActionResult DeleteUser(int id) => Ok(); }""" },
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; class Startup { void Configure(IServiceCollection s) => s.AddAuthorization(); } [AllowAnonymous] class HomeController : Controller { public IActionResult Index() => View(); }""" },
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; [Authorize] class SecureController : Controller { } class AdminController : SecureController { public IActionResult DeleteUser(int id) => Ok(); }""" },
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; class UsersController : ControllerBase { [Authorize] public IActionResult Get() => Ok(); [AllowAnonymous] public IActionResult Count() => Ok(); }""" },
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; class Startup { void Configure(IServiceCollection s) => s.AddAuthorization(); } class C { void M(WebApplication app) { app.MapDelete("/users/{id}", (int id) => Results.Ok()).RequireAuthorization("Admin"); app.MapGet("/info", () => "v1").AllowAnonymous(); } }""" },
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; class Startup { void Configure(IServiceCollection s) => s.AddAuthorization(); } class C { void M(WebApplication app) { var admin = app.MapGroup("/admin").RequireAuthorization(); admin.MapPost("/reset", () => Results.Ok()); var users = admin.MapGroup("/users"); users.MapDelete("/{id}", (int id) => Results.Ok()); } }""" },
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; class Startup { void Configure(IServiceCollection s) => s.AddAuthorization(); } class C { void M(WebApplication app) { var admin = app.MapGroup("/admin"); admin.RequireAuthorization(); admin.MapPost("/reset", () => Results.Ok()); } }""" },
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; class Startup { void Configure(IServiceCollection s) => s.AddAuthorization(); } static class AdminEndpoints { public static void MapAdmin(this IEndpointRouteBuilder routes) => routes.MapPost("/admin/wipe", () => Results.Ok()); } class P { void M(WebApplication app) => app.MapGroup("/api").RequireAuthorization().MapAdmin(); }""" },
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; class Startup { void Configure(IServiceCollection s) => s.AddAuthorization(); } class C { void M(WebApplication app) { app.MapPost("/wipe", [Authorize] () => Results.Ok()); app.MapGet("/ping", Ping); } [AllowAnonymous] static string Ping() => "pong"; }""" },
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; class AdminController : Controller { public IActionResult DeleteUser(int id) => Ok(); } class C { void M(WebApplication app) => app.MapDelete("/users/{id}", (int id) => Results.Ok()); }""" },
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; class Startup { void Configure(IServiceCollection s) => s.AddAuthorization(); } class C { object M(AutoMapper.IMapper mapper, object a, object b) => mapper.Map(a, b); }""" },
        { "csharp/missing-authorization", """using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection; using Microsoft.AspNetCore.Mvc.RazorPages; class Startup { void Configure(IServiceCollection s) { s.AddAuthentication(); s.AddRazorPages(o => o.Conventions.AuthorizeFolder("/")); } } class SecretsModel : PageModel { public void OnGet() { } }""" },

        // Flags on, other types, other cookies, options the rule cannot see
        { "csharp/insecure-cookie", """using Microsoft.AspNetCore.Http; class C { CookieOptions M() => new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict }; }""" },
        { "csharp/insecure-cookie", """class Settings { public bool Secure { get; set; } } class C { void M(Settings s) { s.Secure = false; } }""" },
        { "csharp/insecure-cookie", """using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Authentication.Cookies; class C { void M(CookieAuthenticationOptions o) { o.Cookie.SecurePolicy = CookieSecurePolicy.Always; } }""" },
        { "csharp/insecure-cookie", """using Microsoft.AspNetCore.Http; class C { void M(HttpResponse r, string t) => r.Cookies.Append("session_id", t, new CookieOptions { HttpOnly = true, Secure = true }); }""" },
        { "csharp/insecure-cookie", """using Microsoft.AspNetCore.Http; class C { void M(HttpResponse r, string t) { var o = new CookieOptions { HttpOnly = true }; o.Secure = true; r.Cookies.Append("session_id", t, o); } }""" },
        { "csharp/insecure-cookie", """using Microsoft.AspNetCore.Http; class C { void M(HttpResponse r, string t, CookieOptions o) => r.Cookies.Append("session_id", t, o); }""" },
        { "csharp/insecure-cookie", """using Microsoft.AspNetCore.Http; class C { void M(HttpResponse r) => r.Cookies.Append("theme", "dark"); }""" },
        { "csharp/insecure-cookie", """using Microsoft.AspNetCore.Http; class C { void M(HttpResponse r) => r.Cookies.Append("consideration", "x"); }""" },

        // None, a binder restricting the types, other enums and serializers
        { "csharp/type-name-handling", """using Newtonsoft.Json; class C { JsonSerializerSettings S = new() { TypeNameHandling = TypeNameHandling.None }; }""" },
        { "csharp/type-name-handling", """using Newtonsoft.Json; class C { JsonSerializerSettings S = new() { TypeNameHandling = TypeNameHandling.Auto, SerializationBinder = new KnownTypesBinder() }; }""" },
        { "csharp/type-name-handling", """using Newtonsoft.Json; class C { JsonSerializerSettings M() { var s = new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.Objects }; s.SerializationBinder = new KnownTypesBinder(); return s; } }""" },
        { "csharp/type-name-handling", """enum TypeNameHandling { None, All } class Options { public TypeNameHandling TypeNameHandling { get; set; } } class C { void M(Options o) { o.TypeNameHandling = TypeNameHandling.All; } }""" },
        { "csharp/type-name-handling", """using System.Web.Script.Serialization; class C { object M(string json) => new JavaScriptSerializer().DeserializeObject(json); }""" },

        // Statements, comments, cancellation
        { "csharp/empty-catch", """class C { void M() { try { System.IO.File.Delete("x"); } catch (System.IO.IOException e) { System.Console.Error.WriteLine(e); } } }""" },
        { "csharp/empty-catch", """class C { void M() { try { System.IO.File.Delete("x"); } catch (System.IO.IOException) { /* already gone */ } } }""" },
        { "csharp/empty-catch", "class C { void M() { try { System.IO.File.Delete(\"x\"); } catch (System.IO.IOException)\n{\n    // best effort\n} } }" },
        { "csharp/empty-catch", """using System; using System.Threading.Tasks; class C { async Task M(Task t) { try { await t; } catch (OperationCanceledException) { } } }""" },

        // Explicit bounded request limits and unrelated properties.
        { "csharp/request-size-limit-disabled", """using Microsoft.AspNetCore.Mvc; class UploadController : ControllerBase { [RequestSizeLimit(25_000_000)] public object Post() => null!; }""" },
        { "csharp/request-size-limit-disabled", """using Microsoft.AspNetCore.Server.Kestrel.Core; class C { void M(KestrelServerLimits l) => l.MaxRequestBodySize = 10_485_760; }""" },
        { "csharp/request-size-limit-disabled", """class Settings { public long? MaxRequestBodySize { get; set; } } class C { void M(Settings s) => s.MaxRequestBodySize = null; }""" },

        // 15 paths is at the default maximum; a switch's default label and discard arm add none.
        { "csharp/cyclomatic-complexity", "class C { int M(int a) { " + string.Concat(Enumerable.Repeat("if (a > 0) a++; ", 14)) + "return a; } }" },
        { "csharp/cyclomatic-complexity", "class C { int M(int a) { switch (a) { case 1: return 1; default: return 0; } } int N(int a) => a switch { 1 => 1, _ => 0 }; }" },
        { "csharp/cyclomatic-complexity", "class C { int M(int a) => a; }" },

        // 15 sequential ifs is at the default maximum; a switch scores 1 however many cases it has.
        { "csharp/cognitive-complexity", "class C { int M(int a) { " + string.Concat(Enumerable.Repeat("if (a > 0) a++; ", 15)) + "return a; } }" },
        { "csharp/cognitive-complexity", "class C { int M(int a) { switch (a) { " + string.Concat(Enumerable.Range(1, 20).Select(i => $"case {i}: return {i}; ")) + "default: return 0; } } }" },

        // Single ternaries, sibling ternaries, lambdas/LINQ query bodies, and null-coalescing / switch alternatives.
        { "csharp/nested-ternary", """class C { int M(bool a) => a ? 1 : 2; }""" },
        { "csharp/nested-ternary", """class C { int M(bool a, bool b) => (a ? 1 : 2) + (b ? 3 : 4); }""" },
        { "csharp/nested-ternary", """using System.Linq; class C { object M(bool a, int[] xs) => a ? xs.Select(x => x > 0 ? 1 : 0) : xs; }""" },
        { "csharp/nested-ternary", """using System.Linq; class C { object M(bool a, int[] xs) => a ? (from x in xs select x > 0 ? 1 : 0) : xs; }""" },
        { "csharp/nested-ternary", """class C { int M(int? a, int? b) => (a ?? b) is int v ? v : 0; }""" },
        { "csharp/nested-ternary", """class C { string M(int a) => a switch { 1 => "one", 2 => "two", _ => "other" }; }""" },
        // Tasks, event handlers, lambdas given to Func<Task>, bodies that catch everything.

        // Awaited, finished, guarded by IsCompleted, ContinueWith callbacks, Result of something that is not a task.
        { "csharp/sync-over-async", """using System.Threading.Tasks; class C { async Task<int> M(Task<int> t) => await t; }""" },
        { "csharp/sync-over-async", """using System.Threading.Tasks; class C { async Task<int> M(Task<int> a, Task<int> b) { await Task.WhenAll(a, b); return a.Result + b.Result; } }""" },
        { "csharp/sync-over-async", """using System.Threading.Tasks; class C { int M(Task<int> t) => t.IsCompletedSuccessfully ? t.Result : -1; }""" },
        { "csharp/sync-over-async", """using System.Threading.Tasks; class C { Task<int> M(Task<int> t) => t.ContinueWith(x => x.Result + 1); }""" },
        { "csharp/sync-over-async", """class C { int M(Outcome o) => o.Result; } class Outcome { public int Result { get; set; } }""" },
        { "csharp/sync-over-async", """class C { void M() { System.Threading.Thread.Sleep(100); } }""" },

        // Awaited, kept, discarded on purpose, observed with ContinueWith, not a task.
        { "csharp/unobserved-task", """using System.Threading.Tasks; class C { Task SaveAsync() => Task.CompletedTask; async Task M() { await SaveAsync(); } }""" },
        { "csharp/unobserved-task", """using System.Threading.Tasks; class C { Task SaveAsync() => Task.CompletedTask; void M() { _ = SaveAsync(); } }""" },
        { "csharp/unobserved-task", """using System.Threading.Tasks; class C { Task SaveAsync() => Task.CompletedTask; Task M() { var t = SaveAsync(); return t; } }""" },
        { "csharp/unobserved-task", """using System.Threading.Tasks; class C { Task SaveAsync() => Task.CompletedTask; void M() { SaveAsync().ContinueWith(t => System.Console.WriteLine(t.Exception), TaskContinuationOptions.OnlyOnFaulted); } }""" },
        { "csharp/unobserved-task", """class C { void Save() { } void M() { Save(); } }""" },
        { "csharp/unobserved-task", """using System.Threading.Tasks; class C { Task SaveAsync() => Task.CompletedTask; Task Start() => SaveAsync(); System.Func<Task> M() => () => SaveAsync(); }""" },

        // using, disposed in finally, returned, passed on, stored, nothing to release.
        { "csharp/undisposed-local", """class C { string M(string p) { using var reader = new System.IO.StreamReader(p); return reader.ReadToEnd(); } }""" },
        { "csharp/undisposed-local", """class C { string M(string p) { using (var reader = new System.IO.StreamReader(p)) { return reader.ReadToEnd(); } } }""" },
        { "csharp/undisposed-local", """class C { string M(string p) { var reader = new System.IO.StreamReader(p); try { return reader.ReadToEnd(); } finally { reader.Dispose(); } } }""" },
        { "csharp/undisposed-local", """class C { System.IO.Stream M(string p) { var s = System.IO.File.OpenRead(p); s.Position = 10; return s; } }""" },
        { "csharp/undisposed-local", """class C { System.IO.StreamReader M(string p) { var s = System.IO.File.OpenRead(p); return new System.IO.StreamReader(s); } }""" },
        { "csharp/undisposed-local", """class C { byte[] M() { var m = new System.IO.MemoryStream(); m.WriteByte(1); return m.ToArray(); } }""" },
        { "csharp/undisposed-local", """class C { System.Threading.CancellationToken M() { var cts = new System.Threading.CancellationTokenSource(); cts.Cancel(); return cts.Token; } }""" },
        { "csharp/undisposed-local", """class C { System.Collections.Generic.List<System.IDisposable> all = new(); void M() { var t = new System.Threading.Timer(_ => { }); all.Add(t); } }""" },
        { "csharp/undisposed-local", """class C { System.IO.Stream M(string p) { var reader = new System.IO.StreamReader(p); return reader.BaseStream; } }""" },
        { "csharp/undisposed-local", """class B : System.IDisposable { public B With(int x) => this; public void Dispose() { } } class C { B M() { var b = new B().With(1); return b; } }""" },

        // Disposed in Dispose, injected, static, passed on.
        { "csharp/undisposed-field", """class C : System.IDisposable { private readonly System.Net.Http.HttpClient client = new(); public void Dispose() => client.Dispose(); }""" },
        { "csharp/undisposed-field", """class C : System.IDisposable { private System.Threading.Timer? timer = new(_ => { }); protected virtual void Dispose(bool disposing) { if (disposing) timer?.Dispose(); } public void Dispose() => Dispose(true); }""" },
        { "csharp/undisposed-field", """class C(System.Net.Http.HttpClient client) { private readonly System.Net.Http.HttpClient http = client; }""" },
        { "csharp/undisposed-field", """class C { private static readonly System.Net.Http.HttpClient Shared = new(); }""" },
        { "csharp/undisposed-field", """class C { private readonly System.Net.Http.HttpClientHandler handler = new(); System.Net.Http.HttpClient Create() => new(handler); }""" },
        { "csharp/undisposed-field", """class C { private readonly System.IO.MemoryStream buffer = new(); }""" },
        { "csharp/undisposed-field", """class C { private readonly System.Threading.SemaphoreSlim gate = new(1, 1); }""" },

        // Not disposed by a using, a value read from it, a buffer copied out, a lambda that runs later.
        { "csharp/disposed-object-returned", """class C { System.IO.Stream M(string p) { var s = System.IO.File.OpenRead(p); return s; } }""" },
        { "csharp/disposed-object-returned", """class C { long M(string p) { using var s = System.IO.File.OpenRead(p); return s.Length; } }""" },
        { "csharp/disposed-object-returned", """class C { System.IO.TextReader M(string p) { using var r = new System.IO.StreamReader(p); return new System.IO.StringReader(r.ReadToEnd()); } }""" },
        { "csharp/disposed-object-returned", """class C { byte[] M() { using var m = new System.IO.MemoryStream(); return m.ToArray(); } }""" },
        { "csharp/disposed-object-returned", """class C { void M(string p) { using var s = System.IO.File.OpenRead(p); System.Func<System.IO.Stream> f = () => { return s; }; f(); } }""" },

        // Awaited, read synchronously first, no using, a task that does not use the object.
        { "csharp/task-outlives-using", """using System.Threading.Tasks; class C { async Task<string> M(string u) { using var client = new System.Net.Http.HttpClient(); return await client.GetStringAsync(u); } }""" },
        { "csharp/task-outlives-using", """using System.Threading.Tasks; class C { Task<string> M(string p) { using var r = new System.IO.StreamReader(p); return Task.FromResult(r.ReadToEnd()); } }""" },
        { "csharp/task-outlives-using", """using System.Threading.Tasks; class C { Task<string> M(System.Net.Http.HttpClient c, string u) => c.GetStringAsync(u); }""" },
        { "csharp/task-outlives-using", """using System.Threading.Tasks; class C { Task M(string p) { using var r = new System.IO.StreamReader(p); var n = r.ReadToEnd().Length; return Task.Delay(n); } }""" },

        // Reassigned, safe after dispose, disposed only in a branch, disposed twice, property reads, Close.
        { "csharp/use-after-dispose", """class C { void M(string p) { var r = new System.IO.StreamReader(p); r.Dispose(); r = new System.IO.StreamReader(p); r.ReadToEnd(); r.Dispose(); } }""" },
        { "csharp/use-after-dispose", """class C { byte[] M() { var m = new System.IO.MemoryStream(); m.WriteByte(1); m.Dispose(); return m.ToArray(); } }""" },
        { "csharp/use-after-dispose", """class C { void M(System.IO.Stream s, bool done) { if (done) { s.Dispose(); } s.Flush(); } }""" },
        { "csharp/use-after-dispose", """class C { bool M(System.IO.Stream s) { s.Dispose(); s.Dispose(); return s.CanRead; } }""" },
        { "csharp/use-after-dispose", """class C { void M(System.Data.Common.DbConnection c) { c.Close(); c.Open(); } }""" },

        // Calls the base (also in finally), empty or abstract base methods, other overrides.
        { "csharp/missing-base-dispose", """class S : System.IO.MemoryStream { protected override void Dispose(bool disposing) { try { } finally { base.Dispose(disposing); } } }""" },
        { "csharp/missing-base-dispose", """class B : System.IDisposable { protected virtual void Dispose(bool d) { } public void Dispose() => Dispose(true); } class D : B { protected override void Dispose(bool d) { System.Console.WriteLine(d); } }""" },
        { "csharp/missing-base-dispose", """abstract class B { protected abstract void Dispose(bool d); } class D : B { protected override void Dispose(bool d) { } }""" },
        { "csharp/missing-base-dispose", """class S : System.IO.MemoryStream { public override void Flush() { } }""" },

        // Suppressed (also through Dispose(bool)), no finalizer, overrides.
        { "csharp/missing-suppress-finalize", """class C : System.IDisposable { ~C() => Dispose(false); void Dispose(bool d) { } public void Dispose() { Dispose(true); System.GC.SuppressFinalize(this); } }""" },
        { "csharp/missing-suppress-finalize", """class C : System.IDisposable { ~C() => Dispose(false); void Dispose(bool d) { if (d) System.GC.SuppressFinalize(this); } public void Dispose() => Dispose(true); }""" },
        { "csharp/missing-suppress-finalize", """class C : System.IDisposable { public void Dispose() { } }""" },
        { "csharp/missing-suppress-finalize", """class B : System.IDisposable { ~B() { } public virtual void Dispose() => System.GC.SuppressFinalize(this); } class C : B { public override void Dispose() { base.Dispose(); } }""" },

        { "csharp/todo-comment", "namespace N; class C { void M() { } // Keeps the TO@@DO list in order.\n}" },
        { "csharp/todo-comment", "namespace N; class C { void M() { } // to@@do: lower case is prose\n}" },
        { "csharp/todo-comment", "namespace N; class C { void M() { } // TO@@DOS are counted elsewhere\n}" },
        { "csharp/todo-comment", "namespace N; class C {\n    /// <summary>TO@@DO items, as the dashboard lists them.</summary>\n    void M() { }\n}" },
        { "csharp/todo-comment", """namespace N; class C { string M() => "TO@@DO: not a comment"; }""" },

        { "csharp/missing-namespace", """namespace N; class C { }""" },
        { "csharp/missing-namespace", """namespace N { record R; enum E { A } delegate void D(); }""" },
        { "csharp/missing-namespace", """System.Console.WriteLine("hi"); public partial class Program;""" },

        // Sync caller, sync lambda, already async, inside lock, in-memory streams/readers, Cancel/Dispose, incompatible Span overload.
        { "csharp/prefer-async", """using System.IO; class C { string M(string p) => File.ReadAllText(p); }""" },
        { "csharp/prefer-async", """using System; using System.IO; using System.Threading.Tasks; class C { async Task M(string p) { Action a = () => File.ReadAllText(p); a(); await Task.Yield(); } }""" },
        { "csharp/prefer-async", """using System.IO; using System.Threading.Tasks; class C { async Task<string> M(string p) => await File.ReadAllTextAsync(p); }""" },
        { "csharp/prefer-async", """using System.IO; using System.Threading.Tasks; class C { async Task M(object gate, Stream s) { lock (gate) { s.Flush(); } await Task.Yield(); } }""" },
        { "csharp/prefer-async", """using System.IO; using System.Threading.Tasks; class C { async Task<string> M() { using var r = new StringReader("hi"); await Task.Yield(); return r.ReadToEnd(); } }""" },
        { "csharp/prefer-async", """using System.IO; using System.Threading.Tasks; class C { async Task M(byte[] b) { using var m = new MemoryStream(); await Task.Yield(); m.Write(b, 0, b.Length); } }""" },
        { "csharp/prefer-async", """using System.Threading; using System.Threading.Tasks; class C { async Task M(CancellationTokenSource cts) { cts.Cancel(); await Task.Yield(); } }""" },
        { "csharp/prefer-async", """using System.IO; using System.Threading.Tasks; class C { async Task M(Stream s) { s.Dispose(); await Task.Yield(); } }""" },
        { "csharp/prefer-async", """using System; using System.IO; using System.Threading.Tasks; class C { async Task<int> M(Stream s) { await Task.Yield(); return s.Read(new byte[4].AsSpan()); } }""" },

        // A private lock object, a member of this, System.Threading.Lock, Monitor.Exit alone, a Monitor of another type.
        { "csharp/lock-on-this", """class C { private readonly object gate = new(); int n; void M() { lock (gate) { n++; } } }""" },
        { "csharp/lock-on-this", """class C { private readonly object gate = new(); int n; void M() { lock (this.gate) { n++; } } }""" },
        { "csharp/lock-on-this", """class C { private readonly System.Threading.Lock gate = new(); int n; void M() { lock (gate) { n++; } } }""" },
        { "csharp/lock-on-this", """using System.Threading; class C { private readonly object gate = new(); void M() { Monitor.Enter(gate); try { } finally { Monitor.Exit(this); } } }""" },
        { "csharp/lock-on-this", """class Monitor { public static void Enter(object o) { } } class C { void M() => Monitor.Enter(this); }""" },
        { "csharp/lock-on-this", """class C { void M(Gate g) { g.Enter(this, Missing.Timeout); } }""" },
        { "csharp/lock-on-this", """class C { void M() { Gates.Get().Enter(this, Missing.Timeout); } }""" },

        // Architecture: low coupling, cohesive methods sharing a field or calling each other
        { "csharp/high-coupling", """namespace N { class A {} class B {} class C { A? _a; B? _b; string _s = ""; int _n; } }""" },
        { "csharp/low-cohesion", """namespace N { class C { int _a; int GetA() => _a; int DoubleA() => GetA() * 2; } }""" },
        { "csharp/low-cohesion", """namespace N { record Dto(int X, int Y); }""" },
        { "csharp/low-cohesion", """namespace N { class C(int a, int b) { int _x; int GetA() => a + _x; int GetB() => b + _x; int Sum() => a + b; } }""" },
        { "csharp/low-cohesion", """namespace N { class C(int a) { int _x; int Both() => a + _x; int GetA() => a; int GetX() => _x; } }""" },
        { "csharp/low-cohesion", """namespace N { class C { int _a; int A => _a; int GetA() => _a; int Twice() => A * 2; } }""" },
        { "csharp/low-cohesion", """namespace N { class C { int _a; string Kind => "c"; int GetA() => _a; int Twice() => _a * 2; } }""" },
        { "csharp/low-cohesion", """namespace N { class C { int _a; T Make<T>() where T : new() { _a++; return new T(); } int GetA() { Make<object>(); return _a; } int Count() { Make<object>(); return 1; } } }""" },
        { "csharp/low-cohesion", """namespace N { record R(int X, int Y) { int Sum() => X + Y; int Twice() => X * 2; } }""" },
    };

    [Theory]
    [MemberData(nameof(Positives))]
    public void Finds(string ruleId, string code) => Assert.Contains(ruleId, AnalyzeWithEveryRule(code).Select(f => f.RuleId));

    [Theory]
    [MemberData(nameof(NearMisses))]
    public void Ignores(string ruleId, string code) => Assert.DoesNotContain(ruleId, AnalyzeWithEveryRule(code).Select(f => f.RuleId));

    [Fact]
    public void Every_rule_has_positive_and_negative_cases()
    {
        var rules = TestRules.All.Select(r => r.Id).ToHashSet();

        Assert.Equal(rules, Positives.Select(row => row.Data.Item1).ToHashSet());
        Assert.Equal(rules, NearMisses.Select(row => row.Data.Item1).ToHashSet());
    }

    [Theory]
    [InlineData("""using System.Diagnostics; class C { void M(string f) { Process.Start("bash", "-c \"ls " + f + "\""); } }""", Severity.High)]
    [InlineData("""using System.Diagnostics; class C { void M(string f) { Process.Start("git", "log " + f); } }""", Severity.Medium)]
    [InlineData("""using System.Diagnostics; class C { void M(string f) { var p = new ProcessStartInfo { FileName = "/usr/bin/git", Arguments = $"log {f}" }; } }""", Severity.Medium)]
    public void Arguments_for_a_shell_are_high_and_for_other_programs_medium(string code, Severity severity) =>
        Assert.Equal(severity, Assert.Single(AnalyzeAlone(code)).Severity);

    [Theory]
    [InlineData("""using System.Security.Cryptography; class C { object M() => DES.Create(); }""", Severity.High)]
    [InlineData("""using System.Security.Cryptography; class C { object M() => TripleDES.Create(); }""", Severity.Medium)]
    [InlineData("""using System.Security.Cryptography; class C { void M(Aes a) { a.Mode = CipherMode.ECB; } }""", Severity.Medium)]
    [InlineData("""using System.Xml; class C { void M(XmlDocument d) { d.XmlResolver = new XmlUrlResolver(); } }""", Severity.High)]
    [InlineData("""using System.Xml; class C { XmlReaderSettings M() => new() { DtdProcessing = DtdProcessing.Parse }; }""", Severity.Medium)]
    [InlineData("""using Microsoft.IdentityModel.Tokens; class C { object M() => new TokenValidationParameters { RequireSignedTokens = false }; }""", Severity.High)]
    [InlineData("""using Microsoft.IdentityModel.Tokens; class C { object M() => new TokenValidationParameters { RequireExpirationTime = false }; }""", Severity.Medium)]
    [InlineData("""using Microsoft.AspNetCore.Mvc.Rendering; class C { object M(IHtmlHelper html, string x) => html.Raw($"<b>{x}</b>"); }""", Severity.High)]
    [InlineData("""using Microsoft.AspNetCore.Mvc.Rendering; class C { object M(IHtmlHelper html, string x) => html.Raw(x); }""", Severity.Medium)]
    [InlineData("""using Microsoft.AspNetCore.Mvc; class WebController : Controller { [HttpPost, IgnoreAntiforgeryToken] public object Post() => null!; }""", Severity.High)]
    [InlineData("""using Microsoft.AspNetCore.Mvc; [ApiController] class ApiItemsController : ControllerBase { [HttpPost, IgnoreAntiforgeryToken] public object Post() => null!; }""", Severity.Medium)]
    [InlineData("""using Microsoft.AspNetCore.Cors.Infrastructure; class C { void M(CorsPolicyBuilder p) => p.SetIsOriginAllowed(_ => true).AllowCredentials(); }""", Severity.High)]
    [InlineData("""using Microsoft.AspNetCore.Cors.Infrastructure; class C { void M(CorsPolicyBuilder p) => p.AllowAnyOrigin(); }""", Severity.Medium)]
    [InlineData("""using System.Net.Http; using System.Threading.Tasks; using Microsoft.AspNetCore.Mvc; class PController : ControllerBase { [HttpGet] public Task<string> Go(HttpClient h, string url) => h.GetStringAsync(url); }""", Severity.High)]
    [InlineData("""using System.Net.Http; using System.Threading.Tasks; using Microsoft.AspNetCore.Mvc; class PController : ControllerBase { [HttpGet] public Task<string> Go(HttpClient h, string id) => h.GetStringAsync($"https://api.internal/v1/{id}"); }""", Severity.Medium)]
    [InlineData("""using System.Threading.Tasks; class C { async Task<int> M(Task<int> t) { await Task.Yield(); return t.Result; } }""", Severity.Medium)]
    [InlineData("""using System.Threading.Tasks; class C { int M(Task<int> t) => t.Result; }""", Severity.Low)]
    public void Severities_follow_the_risk(string code, Severity severity) =>
        Assert.Equal(severity, Assert.Single(AnalyzeAlone(code)).Severity);

    [Fact]
    public void Null_dereferences_are_found_when_the_project_turns_nullable_analysis_off()
    {
        const string Code = """class C { int M(object o) { var s = o as string; return s.Length; } int N(string s) => s.Length; }""";
        var unit = SourceOnlyCompilation.Create([("Code.cs", Code)], TestContext.Current.CancellationToken);
        var compilation = unit.Compilation.WithOptions(((Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions)unit.Compilation.Options)
            .WithNullableContextOptions(Microsoft.CodeAnalysis.NullableContextOptions.Disable));
        var tree = unit.Trees.Single();

        var findings = new CSharpAnalyzer(TestRules.All).Analyze("Code.cs", tree.GetRoot(TestContext.Current.CancellationToken), compilation.GetSemanticModel(tree), TestContext.Current.CancellationToken)
            .Where(f => f.RuleId == "csharp/null-dereference").ToList();

        var finding = Assert.Single(findings);
        Assert.Equal(("csharp/null-dereference", Severity.Low), (finding.RuleId, finding.Severity));
        Assert.Contains("'s' may be null", finding.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""using System.Threading.Tasks; class C { int M(Task<int> t) { if (!t.Wait(1000) || t.Result < 0) return -1; return 0; } }""")]
    [InlineData("""using System.Threading.Tasks; class C { int M(Task<int> t) { if (!t.Wait(1000)) return -1; return t.Result; } }""")]
    public void Result_after_a_wait_with_a_timeout_is_not_reported_again(string code)
    {
        var finding = Assert.Single(AnalyzeAlone(code));

        Assert.Equal(("csharp/sync-over-async", Severity.Low), (finding.RuleId, finding.Severity));
        Assert.StartsWith(".Wait()", finding.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Local_connection_strings_are_low()
    {
        var finding = Assert.Single(AnalyzeAlone("""class C { string M() => "Host=localhost;Port=5432;Username=dev;Pass@@word=devpass1"; }"""));

        Assert.Equal(Severity.Low, finding.Severity);
        Assert.Contains("local server", finding.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Messages_never_contain_the_credential()
    {
        var findings = AnalyzeAlone("""class C { const string DbPassword = "hunter2"; string M() => "Server=db;Pass@@word=Winter2025;"; }""");

        Assert.Equal(2, findings.Count);
        Assert.All(findings, f => Assert.DoesNotContain("hunter2", f.Message, StringComparison.Ordinal));
        Assert.All(findings, f => Assert.DoesNotContain("Winter2025", f.Message, StringComparison.Ordinal));
    }

    [Fact]
    public void Findings_name_the_member_and_link_the_cwe()
    {
        var finding = Assert.Single(AnalyzeAlone("""namespace Shop; class Orders { byte[] Hash(byte[] b) => System.Security.Cryptography.MD5.HashData(b); }"""));

        Assert.Equal(FindingKind.Sast, finding.Kind);
        Assert.Equal(new Uri("https://cwe.mitre.org/data/definitions/328.html"), finding.HelpUri);
        Assert.Equal(Fingerprint.Compute("csharp/weak-hash", "Code.cs", "Shop.Orders.Hash(byte[])", "System.Security.Cryptography.MD5.HashData(b)"), finding.Fingerprint);
    }

    [Fact]
    public void Fingerprints_ignore_lines_and_formatting_but_not_the_member()
    {
        const string Code = "class C { byte[] Hash(byte[] b) => System.Security.Cryptography.MD5.HashData(b); }";

        var original = AnalyzeAlone(Code).Single().Fingerprint;
        var moved = AnalyzeAlone("\n\n// moved\n" + Code.Replace("HashData(b)", "HashData( b )", StringComparison.Ordinal).Replace("(b)", "(b)", StringComparison.Ordinal)).Single();
        var renamed = AnalyzeAlone(Code.Replace("Hash(", "Digest(", StringComparison.Ordinal)).Single().Fingerprint;

        Assert.Equal(4, moved.Location.StartLine);
        Assert.NotEqual(original, renamed);
        Assert.Equal(AnalyzeAlone("\n\n" + Code).Single().Fingerprint, original);
    }

    [Fact]
    public void Async_void_fingerprints_ignore_the_method_body_and_distinguish_methods()
    {
        var first = Assert.Single(AnalyzeAlone("""using System.Threading.Tasks; class C { async void Save() { await Task.Yield(); } }"""));
        var edited = Assert.Single(AnalyzeAlone("""using System.Threading.Tasks; class C { async void Save() { await Task.Delay(1); await Task.Yield(); } }"""));
        var both = AnalyzeAlone("""using System.Threading.Tasks; class C { async void Save() => await Task.Yield(); async void Load() => await Task.Yield(); }""");

        Assert.Equal(first.Fingerprint, edited.Fingerprint);
        Assert.Equal(2, both.Select(f => f.Fingerprint).Distinct().Count());
    }

    [Fact]
    public void Missing_authorization_reads_the_defaults_in_other_files()
    {
        const string Usings = "using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Builder; using Microsoft.AspNetCore.Http; using Microsoft.AspNetCore.Mvc; using Microsoft.Extensions.DependencyInjection;\n";
        const string Controller = Usings + "class AdminController : Controller { public IActionResult DeleteUser(int id) => Ok(); }";
        const string Endpoints = Usings + "static class AdminEndpoints { public static IEndpointRouteBuilder MapAdmin(this IEndpointRouteBuilder routes) { routes.MapPost(\"/wipe\", () => Results.Ok()); return routes; } }";

        var open = Usings + "class P { void M(IServiceCollection s, WebApplication app) { s.AddAuthentication(); app.MapGroup(\"/admin\").MapAdmin(); } }";
        var groupProtected = Usings + "class P { void M(IServiceCollection s, WebApplication app) { s.AddAuthentication(); app.MapGroup(\"/admin\").RequireAuthorization().MapAdmin(); } }";
        var fallback = Usings + "class P { void M(IServiceCollection s, WebApplication app) { s.AddAuthorization(o => o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build()); app.MapGroup(\"/admin\").MapAdmin(); } }";

        Assert.Equal(2, AnalyzeFiles(("Program.cs", open), ("AdminController.cs", Controller), ("AdminEndpoints.cs", Endpoints)).Count(f => f.RuleId == "csharp/missing-authorization"));
        Assert.Equal(["AdminController.cs"], AnalyzeFiles(("Program.cs", groupProtected), ("AdminController.cs", Controller), ("AdminEndpoints.cs", Endpoints)).Where(f => f.RuleId == "csharp/missing-authorization").Select(f => f.Location.FilePath));
        Assert.DoesNotContain(AnalyzeFiles(("Program.cs", fallback), ("AdminController.cs", Controller), ("AdminEndpoints.cs", Endpoints)), f => f.RuleId == "csharp/missing-authorization");
    }

    private static List<Finding> AnalyzeFiles(params (string Path, string Code)[] files)
    {
        var unit = SourceOnlyCompilation.Create(files);
        var analyzer = new CSharpAnalyzer(TestRules.All);
        return [.. unit.Trees.SelectMany(t => analyzer.Analyze(t.FilePath, t.GetRoot(), unit.Compilation.GetSemanticModel(t), TestContext.Current.CancellationToken))];
    }

    private const string MissingNamespace = "csharp/missing-namespace";

    /// <summary>Every rule's findings but <c>csharp/missing-namespace</c>: most snippets declare their types globally to stay short.</summary>
    internal static List<Finding> Analyze(string code) => [.. AnalyzeWithEveryRule(code).Where(f => f.RuleId != MissingNamespace)];

    /// <summary>
    /// The findings of the rules under test in this file: its snippets were written for one rule each, and the rules in
    /// <c>RuleTests.SonarQube.cs</c> also find code smells in them.
    /// </summary>
    private static List<Finding> AnalyzeAlone(string code) =>
        [.. Analyze(code).Where(f => !SonarQubePositives.Any(r => r.Rule == f.RuleId))];

    private static List<Finding> AnalyzeWithEveryRule(string code)
    {
        code = code.Replace("@@", string.Empty, StringComparison.Ordinal);
        var unit = SourceOnlyCompilation.Create([("Code.cs", code)]);
        var tree = unit.Trees.Single();
        return [.. new CSharpAnalyzer(TestRules.All).Analyze("Code.cs", tree.GetRoot(), unit.Compilation.GetSemanticModel(tree), TestContext.Current.CancellationToken)];
    }
}
