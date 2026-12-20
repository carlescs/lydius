namespace Lydius.Rules.CSharp.Tests;

/// <summary>Cases for the reliability and security rules that cover SonarQube's C# bug and vulnerability rules (ADR 0076).</summary>
public sealed partial class RuleTests
{
    private static readonly (string RuleId, string Code)[] MorePositives =
    [
        // Identical operands
        ("csharp/identical-operands", """class C { bool M(int a) => a == a; }"""),
        ("csharp/identical-operands", """class C { bool M(bool x, bool y) => (x && y) || (x && y); }"""),
        ("csharp/identical-operands", """class C { int M(int n) => n - (n); }"""),
        ("csharp/identical-operands", """class C { string M(string? s) => s ?? s; }"""),

        // Self-assignment
        ("csharp/self-assignment", """class C { string name = ""; C(string n) { name = name; } }"""),
        ("csharp/self-assignment", """class C { int X { get; set; } void M() { this.X = X; } }"""),

        // Duplicate condition
        ("csharp/duplicate-condition", """class C { int M(int a) { if (a == 1) return 1; else if (a == 2) return 2; else if (a == 1) return 3; return 0; } }"""),
        ("csharp/duplicate-condition", """class C { int M(bool x, bool y) { if (x && y) return 1; else if ((x && y)) return 2; return 0; } }"""),

        // Reversed operators
        ("csharp/reversed-operator", """class C { void M(int x, int y) { x =+ y; } }"""),
        ("csharp/reversed-operator", """class C { void M(int x, int y) { x =- y; } }"""),
        ("csharp/reversed-operator", """class C { void M(bool x, bool y) { x =! y; } }"""),

        // Doubled prefix operators
        ("csharp/doubled-prefix-operator", """class C { bool M(bool b) => !!b; }"""),
        ("csharp/doubled-prefix-operator", """class C { int M(int i) => ~(~i); }"""),

        // Identical branches
        ("csharp/identical-branches", """class C { int M(bool b) { if (b) { return 1; } else { return 1; } } }"""),
        ("csharp/identical-branches", """class C { int M(int a) { if (a > 0) return 1; else if (a < 0) return 1; else return 1; } }"""),
        ("csharp/identical-branches", """class C { int M(bool b, int x) => b ? x : x; }"""),
        ("csharp/identical-branches", """class C { int M(int a) { switch (a) { case 1: return 2; default: return 2; } } }"""),
        ("csharp/identical-branches", """class C { int M(int a) => a switch { 1 => 5, 2 => 5, _ => 5 }; }"""),

        // Broken for loops
        ("csharp/broken-for-loop", """class C { void M(int n) { for (var i = 0; i < n; i--) { } } }"""),
        ("csharp/broken-for-loop", """class C { void M(int n) { for (var i = n; i > 0; i += 1) { } } }"""),
        ("csharp/broken-for-loop", """class C { void M(int n) { for (var i = 0; n > i; i -= 2) { } } }"""),
        ("csharp/broken-for-loop", """class C { void M() { for (var i = 0; i > 10; i++) { } } }"""),

        // Loops that run at most once
        ("csharp/single-iteration-loop", """class C { int M(int[] xs) { foreach (var x in xs) { System.Console.WriteLine(x); return x; } return 0; } }"""),
        ("csharp/single-iteration-loop", """class C { void M(int n) { for (var i = 0; i < n; i++) { System.Console.WriteLine(i); break; } } }"""),
        ("csharp/single-iteration-loop", """class C { void M(System.Func<bool> f) { while (f()) { throw new System.InvalidOperationException(); } } }"""),

        // Useless increments
        ("csharp/useless-increment", """class C { int M(int i) { i = i++; return i; } }"""),
        ("csharp/useless-increment", """class C { int M() { var i = 0; return i++; } }"""),
        ("csharp/useless-increment", """class C { int M(int i) => i--; }"""),

        // Pointless size checks
        ("csharp/collection-size-check", """class C { bool M(System.Collections.Generic.List<int> l) => l.Count >= 0; }"""),
        ("csharp/collection-size-check", """class C { bool M(int[] a) => a.Length < 0; }"""),
        ("csharp/collection-size-check", """using System.Linq; class C { bool M(int[] a) => 0 <= a.Count(); }"""),

        // Values overwritten at once
        ("csharp/overwritten-element", """class C { void M(System.Collections.Generic.Dictionary<string, int> d) { d["a"] = 1; d["a"] = 2; } }"""),
        ("csharp/overwritten-element", """class C { int X; void M(C c) { c.X = 1; c.X = 2; } }"""),

        // Lambdas removed from events
        ("csharp/anonymous-unsubscribe", """class C { event System.EventHandler? E; void M() { E -= (s, e) => { }; } }"""),
        ("csharp/anonymous-unsubscribe", """class C { void M(System.AppDomain d) { d.ProcessExit -= delegate { }; } }"""),

        // Flags enums
        ("csharp/flags-enum-values", """[System.Flags] enum E { A = 1, B = 2, C }"""),
        ("csharp/flags-enum-values", """[System.FlagsAttribute] enum E { None, A, B, C }"""),

        // Exceptions not thrown
        ("csharp/exception-not-thrown", """class C { void M(int a) { if (a < 0) { new System.ArgumentOutOfRangeException(nameof(a)); } } }"""),
        ("csharp/exception-not-thrown", """class C { void M() { new MissingThingException(); } }"""),

        // Finalizers that throw
        ("csharp/finalizer-throws", """class C { ~C() { throw new System.InvalidOperationException(); } }"""),
        ("csharp/finalizer-throws", """class C { object? o; ~C() { var x = o ?? throw new System.InvalidOperationException(); } }"""),

        // Debug.Assert with side effects
        ("csharp/debug-assert-side-effect", """using System.Diagnostics; class C { void M(System.Collections.Generic.List<int> l) { Debug.Assert(l.Remove(1)); } }"""),
        ("csharp/debug-assert-side-effect", """class C { int n; void M() { System.Diagnostics.Debug.Assert(++n > 0); } }"""),

        // SQL literals run together
        ("csharp/sql-missing-whitespace", """class C { string M() => "SELECT id FROM users" + "WHERE id = @id"; }"""),
        ("csharp/sql-missing-whitespace", """class C { string M(string t) => "select a, b" + "from t " + t; }"""),

        // Floating-point equality
        ("csharp/float-equality", """class C { bool M(double a, double b) => a == b; }"""),
        ("csharp/float-equality", """class C { bool M(float a) => a != 0.1f; }"""),

        // NaN comparisons
        ("csharp/nan-comparison", """class C { bool M(double d) => d == double.NaN; }"""),
        ("csharp/nan-comparison", """class C { bool M(float f) => float.NaN != f; }"""),

        // Ignored return values
        ("csharp/ignored-return-value", """class C { void M(string s) { s.Trim(); } }"""),
        ("csharp/ignored-return-value", """using System.Linq; class C { void M(int[] a) { a.Where(x => x > 1); } }"""),
        ("csharp/ignored-return-value", """class C { void M(System.DateTime d) { d.AddDays(1); } }"""),
        ("csharp/ignored-return-value", """using System.Collections.Immutable; class C { void M(ImmutableList<int> l) { l.Add(1); } }"""),

        // Stream read counts
        ("csharp/unchecked-stream-read", """class C { void M(System.IO.Stream s, byte[] b) { s.Read(b, 0, b.Length); } }"""),
        ("csharp/unchecked-stream-read", """class C { async System.Threading.Tasks.Task M(System.IO.FileStream s, byte[] b) { await s.ReadAsync(b); } }"""),

        // Unsafe lock objects
        ("csharp/unsafe-lock-object", """class C { void M() { lock (typeof(C)) { } } }"""),
        ("csharp/unsafe-lock-object", """class C { void M() { lock ("gate") { } } }"""),
        ("csharp/unsafe-lock-object", """class C { object gate = new(); void M() { lock (gate) { } } }"""),
        ("csharp/unsafe-lock-object", """class C { void M() { var gate = new object(); lock (gate) { } } }"""),

        // Locks not released in finally
        ("csharp/unreleased-lock", """using System.Threading; class C { readonly object g = new(); void M() { Monitor.Enter(g); System.Console.WriteLine(); Monitor.Exit(g); } }"""),
        ("csharp/unreleased-lock", """using System.Threading; class C { readonly ReaderWriterLockSlim l = new(); void M() { l.EnterWriteLock(); } }"""),
        ("csharp/unreleased-lock", """using System.Threading; class C { void M(Mutex m) { m.WaitOne(); try { } finally { } } }"""),

        // Invalid format strings
        ("csharp/invalid-format-string", """class C { string M(int a) => string.Format("{0} {1}", a); }"""),
        ("csharp/invalid-format-string", """class C { void M(int a) => System.Console.WriteLine("{0", a); }"""),
        ("csharp/invalid-format-string", """class C { void M(System.Text.StringBuilder sb, int a) => sb.AppendFormat("{x}", a); }"""),
        ("csharp/invalid-format-string", """class C { string M(int a, int b) => string.Format("{2}", new object[] { a, b }); }"""),

        // Infinite recursion
        ("csharp/infinite-recursion", """class C { int count; public int Count => Count; }"""),
        ("csharp/infinite-recursion", """class C { int count; public int Count { get { return count; } set { this.Count = value; } } }"""),
        ("csharp/infinite-recursion", """class C { void M(int n) { M(n); } }"""),
        ("csharp/infinite-recursion", """class C { int M(int n) => this.M(n + 1); }"""),

        // Equals without GetHashCode
        ("csharp/equals-without-gethashcode", """class C { int x; public override bool Equals(object? o) => o is C c && c.x == x; }"""),
        ("csharp/equals-without-gethashcode", """struct S { int x; public override int GetHashCode() => x; }"""),

        // Thread.Suspend and Thread.Resume
        ("csharp/thread-suspend-resume", """class C { void M(System.Threading.Thread t) { t.Suspend(); } }"""),
        ("csharp/thread-suspend-resume", """class C { void M(System.Threading.Thread t) { t.Resume(); } }"""),

        // SafeHandle.DangerousGetHandle
        ("csharp/dangerous-get-handle", """class C { System.IntPtr M(Microsoft.Win32.SafeHandles.SafeFileHandle h) => h.DangerousGetHandle(); }"""),

        // ThreadStatic
        ("csharp/thread-static-misuse", """class C { [System.ThreadStatic] static int count = 1; }"""),
        ("csharp/thread-static-misuse", """class C { [System.ThreadStatic] int count; }"""),

        // Null tasks and strings
        ("csharp/unexpected-null-return", """using System.Threading.Tasks; class C { Task M() { return null!; } }"""),
        ("csharp/unexpected-null-return", """using System.Threading.Tasks; class C { Task<int>? M() => null; }"""),
        ("csharp/unexpected-null-return", """class C { public override string ToString() { return null!; } }"""),
        ("csharp/unexpected-null-return", """using System; using System.Threading.Tasks; class C { Func<Task?> F = () => null; }"""),

        // Collections passed to themselves
        ("csharp/collection-passed-to-itself", """class C { void M(System.Collections.Generic.List<int> l) { l.AddRange(l); } }"""),
        ("csharp/collection-passed-to-itself", """class C { void M(System.Collections.Generic.HashSet<int> s) { s.UnionWith(s); } }"""),

        // Shifts out of range
        ("csharp/shift-out-of-range", """class C { int M(int x) => x << 32; }"""),
        ("csharp/shift-out-of-range", """class C { long M(long x) => x >> 0; }"""),
        ("csharp/shift-out-of-range", """class C { void M(ref byte b) { b <<= 40; } }"""),

        // Integer division converted to floating point
        ("csharp/integer-division-to-float", """class C { double M(int done, int total) { double ratio = done / total; return ratio; } }"""),
        ("csharp/integer-division-to-float", """class C { decimal M(long a) => a / 3; }"""),
        ("csharp/integer-division-to-float", """class C { void N(double d) { } void M(int a) => N(a / 2); }"""),

        // Invalid regular expressions
        ("csharp/invalid-regex", """class C { object M() => new System.Text.RegularExpressions.Regex("[a-z"); }"""),
        ("csharp/invalid-regex", """using System.Text.RegularExpressions; class C { bool M(string s) => Regex.IsMatch(s, "(?<x", RegexOptions.IgnoreCase); }"""),

        // ReferenceEquals on value types
        ("csharp/value-type-reference-equals", """class C { bool M(int a, int b) => ReferenceEquals(a, b); }"""),
        ("csharp/value-type-reference-equals", """struct S { } class C { bool M(S s, object o) => object.ReferenceEquals(o, s); }"""),

        // Caller information parameters
        ("csharp/caller-info-order", """using System.Runtime.CompilerServices; class C { void Log([CallerMemberName] string member = "", int level = 0) { } }"""),

        // Weak TLS protocols
        ("csharp/weak-tls-protocol", """using System.Security.Authentication; class C { SslProtocols M() => SslProtocols.Tls11; }"""),
        ("csharp/weak-tls-protocol", """class C { void M() { System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.Ssl3 | System.Net.SecurityProtocolType.Tls12; } }"""),

        // Weak keys
        ("csharp/weak-crypto-key", """using System.Security.Cryptography; class C { RSA M() => RSA.Create(1024); }"""),
        ("csharp/weak-crypto-key", """class C { object M() => new System.Security.Cryptography.RSACryptoServiceProvider(512); }"""),
        ("csharp/weak-crypto-key", """using System.Security.Cryptography; class C { void M(RSA rsa) { rsa.KeySize = 1024; } }"""),
        ("csharp/weak-crypto-key", """using System.Security.Cryptography; class C { DSA M() => DSA.Create(1024); }"""),

        // Weak password hashing
        ("csharp/weak-password-hashing", """using System.Security.Cryptography; class C { byte[] M(string p) => Rfc2898DeriveBytes.Pbkdf2(p, new byte[] { 1, 2, 3, 4 }, 600000, HashAlgorithmName.SHA256, 32); }"""),
        ("csharp/weak-password-hashing", """using System.Security.Cryptography; class C { byte[] M(string p, byte[] salt) => Rfc2898DeriveBytes.Pbkdf2(p, salt, 1000, HashAlgorithmName.SHA256, 32); }"""),
        ("csharp/weak-password-hashing", """using System.Security.Cryptography; class C { object M(string p, byte[] salt) => new Rfc2898DeriveBytes(p, salt); }"""),
        ("csharp/weak-password-hashing", """using System.Security.Cryptography; class C { static readonly byte[] Salt = System.Text.Encoding.UTF8.GetBytes("pepper"); object M(string p) => new Rfc2898DeriveBytes(p, Salt, 600000, HashAlgorithmName.SHA256); }"""),

        // Predictable IVs
        ("csharp/predictable-iv", """using System.Security.Cryptography; class C { void M(Aes aes) { aes.IV = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 }; } }"""),
        ("csharp/predictable-iv", """using System.Security.Cryptography; class C { ICryptoTransform M(Aes aes, byte[] key) => aes.CreateEncryptor(key, System.Text.Encoding.ASCII.GetBytes("0000000000000000")); }"""),
        ("csharp/predictable-iv", """using System.Security.Cryptography; class C { static readonly byte[] Iv = new byte[16] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }; byte[] M(Aes aes, byte[] d) => aes.EncryptCbc(d, Iv); }"""),

        // Hard-coded signing keys
        ("csharp/hardcoded-signing-key", """class C { object M() => new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes("my-sign@@ing-key-for-tokens-2024")); }"""),
        ("csharp/hardcoded-signing-key", """using System.Security.Cryptography; class C { object M() => new HMACSHA256("k3y@@-v4lue"u8.ToArray()); }"""),
        ("csharp/hardcoded-signing-key", """using System.Security.Cryptography; class C { byte[] M(byte[] d) => HMACSHA256.HashData(new byte[] { 1, 2, 3 }, d); }"""),

        // Clear-text protocols
        ("csharp/cleartext-protocol", """class C { System.Uri M() => new System.Uri("http://api.company.io/v1"); }"""),
        ("csharp/cleartext-protocol", """class C { System.Threading.Tasks.Task<string> M(System.Net.Http.HttpClient h) => h.GetStringAsync("http://status.company.io/health"); }"""),
        ("csharp/cleartext-protocol", """class C { void M(System.Net.Mail.SmtpClient s) { s.EnableSsl = false; } }"""),
        ("csharp/cleartext-protocol", """class C { object M() => System.Net.WebRequest.Create("ftp://files.company.io/report.csv"); }"""),

        // Insecure temporary files
        ("csharp/insecure-temp-file", """class C { string M() => System.IO.Path.GetTempFileName(); }"""),

        // Unauthenticated LDAP
        ("csharp/unauthenticated-ldap", """using System.DirectoryServices; class C { object M(string path) => new DirectoryEntry(path, "u", "p", AuthenticationTypes.None); }"""),
        ("csharp/unauthenticated-ldap", """class C { void M(System.DirectoryServices.DirectoryEntry e) { e.AuthenticationType = System.DirectoryServices.AuthenticationTypes.Anonymous; } }"""),

        // Files accessible to everyone
        ("csharp/world-accessible-file", """using System.IO; class C { void M(string p) { File.SetUnixFileMode(p, UnixFileMode.UserRead | UnixFileMode.OtherWrite); } }"""),
        ("csharp/world-accessible-file", """using System.Security.AccessControl; class C { object M() => new FileSystemAccessRule("Everyone", FileSystemRights.FullControl, AccessControlType.Allow); }"""),

        // Custom cryptography
        ("csharp/custom-crypto", """using System.Security.Cryptography; class MyHash : HashAlgorithm { public override void Initialize() { } protected override void HashCore(byte[] a, int s, int c) { } protected override byte[] HashFinal() => []; }"""),

        // Unsafe code
        ("csharp/unsafe-code", """class C { unsafe void M(byte* p) { *p = 0; } }"""),
        ("csharp/unsafe-code", """class C { void M(int[] a) { unsafe { fixed (int* p = a) { *p = 1; } } } }"""),

        // Empty database passwords
        ("csharp/empty-database-password", """class C { string M() => "Server=db.prod.internal;Database=app;User Id=sa;Password=;"; }"""),
        ("csharp/empty-database-password", """class C { string M() => "Data Source=10.0.0.5;Uid=root;Pwd="; }"""),

        // Code smells
        ("csharp/empty-statement", """class C { void M(bool b) { if (b); System.Console.WriteLine(); } }"""),
        ("csharp/empty-statement", """class C { void M() { ; } }"""),

        ("csharp/redundant-boolean-literal", """class C { bool M(bool x) => x == true; }"""),
        ("csharp/redundant-boolean-literal", """class C { bool M(bool x) => x || false; }"""),
        ("csharp/redundant-boolean-literal", """class C { bool M(bool x) => x ? true : false; }"""),

        ("csharp/collapsible-if", """class C { void M(bool a, bool b) { if (a) { if (b) { System.Console.WriteLine(); } } } }"""),
        ("csharp/collapsible-if", """class C { void M(bool a, bool b) { if (a) if (b) System.Console.WriteLine(); } }"""),

        ("csharp/inverted-boolean-check", """class C { bool M(int a, int b) => !(a == b); }"""),
        ("csharp/inverted-boolean-check", """class C { bool M(int a, int b) => !(a < b); }"""),
        ("csharp/inverted-boolean-check", """class C { bool M(object o) => !(o is string); }"""),

        ("csharp/useless-catch", """class C { void M() { try { System.Console.WriteLine(); } catch { throw; } } }"""),

        ("csharp/empty-method", """class C { void M() { } }"""),

        ("csharp/abstract-public-constructor", """abstract class C { public C() { } }"""),

        ("csharp/utility-class-constructor", """class Helper { public static int Add(int a, int b) => a + b; }"""),

        ("csharp/non-flags-enum-bitwise", """enum Color { Red = 1, Blue = 2 } class C { Color M(Color a, Color b) => a | b; }"""),
        ("csharp/non-flags-enum-bitwise", """enum Color { Red = 1, Blue = 2 } class C { void M(ref Color a) { a &= Color.Red; } }"""),

        ("csharp/redundant-jump", """class C { void M() { System.Console.WriteLine(); return; } }"""),
        ("csharp/redundant-jump", """class C { void M(int[] xs) { foreach (var x in xs) { System.Console.WriteLine(x); continue; } } }"""),

        ("csharp/default-field-initializer", """class C { int _count = 0; bool _flag = false; string? _name = null; }"""),

        ("csharp/too-many-parameters", """class C { void M(int a, int b, int c, int d, int e, int f, int g, int h) { } }"""),
    ];

    private static readonly (string RuleId, string Code)[] MoreNearMisses =
    [
        // Different operands, side effects, a NaN test, shifts.
        ("csharp/identical-operands", """class C { bool M(int a, int b) => a == b; }"""),
        ("csharp/identical-operands", """class C { bool M(System.Func<int> f) => f() == f(); }"""),
        ("csharp/identical-operands", """class C { bool M(double d) => d != d; }"""),
        ("csharp/identical-operands", """class C { int M(int a) => a * a + (a << a); }"""),

        // Object initializers, parameters stored in fields.
        ("csharp/self-assignment", """class C { int X { get; set; } C Make(int X) => new C { X = X }; }"""),
        ("csharp/self-assignment", """class C { string name = ""; C(string name) { this.name = name; } }"""),

        // Different conditions, conditions with side effects.
        ("csharp/duplicate-condition", """class C { int M(int a) { if (a == 1) return 1; else if (a == 2) return 2; return 0; } }"""),
        ("csharp/duplicate-condition", """class C { int M(System.Func<bool> f) { if (f()) return 1; else if (f()) return 2; return 0; } }"""),

        // Spaced and compound operators.
        ("csharp/reversed-operator", """class C { void M(int x, int y) { x = -y; x += y; x=-1; } }"""),
        ("csharp/reversed-operator", """class C { void M(bool x, bool y) { x = !y; } }"""),

        // One operator, null-forgiving.
        ("csharp/doubled-prefix-operator", """class C { bool M(bool b) => !b; }"""),
        ("csharp/doubled-prefix-operator", """class C { int M(string? s) => s!.Length + -(-1); }"""),

        // Different branches, if without else, switch without default.
        ("csharp/identical-branches", """class C { int M(bool b) { if (b) { return 1; } else { return 2; } } }"""),
        ("csharp/identical-branches", """class C { int M(int a) { if (a > 0) return 1; else if (a < 0) return 1; return 0; } }"""),
        ("csharp/identical-branches", """class C { int M(int a) { switch (a) { case 1: return 2; case 2: return 2; } return 0; } }"""),
        ("csharp/identical-branches", """class C { int M(bool b, int x, int y) => b ? x : y; }"""),

        // Normal loops, non-constant bounds.
        ("csharp/broken-for-loop", """class C { void M(int n) { for (var i = 0; i < n; i++) { } for (var j = n; j > 0; j--) { } for (var k = 0; n > k; k += 2) { } } }"""),
        ("csharp/broken-for-loop", """class C { void M(int s) { for (var i = s; i < 10; i++) { } for (var i = 10; i > 0; i--) { } } }"""),

        // Conditional exits, continue.
        ("csharp/single-iteration-loop", """class C { int M(int[] xs) { foreach (var x in xs) { if (x > 0) return x; } return 0; } }"""),
        ("csharp/single-iteration-loop", """class C { void M(System.Func<bool> f) { while (true) { if (f()) continue; break; } } }"""),

        // Prefix forms, captured counters, fields.
        ("csharp/useless-increment", """class C { int M(int i) { i = ++i; return i; } }"""),
        ("csharp/useless-increment", """class C { System.Func<int> M() { var i = 0; return () => i++; } }"""),
        ("csharp/useless-increment", """class C { int n; int M() => n++; }"""),

        // Meaningful size checks.
        ("csharp/collection-size-check", """class C { bool M(System.Collections.Generic.List<int> l, int[] a) => l.Count > 0 && a.Length == 0; }"""),
        ("csharp/collection-size-check", """class C { bool M(double d) => d >= 0; }"""),

        // Different keys, values reading the target, statements in between.
        ("csharp/overwritten-element", """class C { void M(System.Collections.Generic.Dictionary<string, int> d) { d["a"] = 1; d["b"] = 2; } }"""),
        ("csharp/overwritten-element", """class C { void M(int[] a) { a[0] = 1; a[0] = a[0] + 1; } }"""),
        ("csharp/overwritten-element", """class C { int X; void M(C c) { c.X = 1; System.Console.WriteLine(c.X); c.X = 2; } }"""),

        // Named handlers, adding a lambda.
        ("csharp/anonymous-unsubscribe", """class C { event System.EventHandler? E; void H(object? s, System.EventArgs e) { } void M() { E -= H; E += (s, e) => { }; } }"""),
        ("csharp/anonymous-unsubscribe", """class C { void M(int x) { x -= 1; } }"""),

        // Explicit values, single bits, enums without [Flags].
        ("csharp/flags-enum-values", """[System.Flags] enum E { None = 0, A = 1, B = 2, AB = A | B }"""),
        ("csharp/flags-enum-values", """[System.Flags] enum E { None, A }"""),
        ("csharp/flags-enum-values", """enum E { A, B, C, D }"""),

        // Thrown, returned, stored.
        ("csharp/exception-not-thrown", """class C { void M() { throw new System.InvalidOperationException(); } }"""),
        ("csharp/exception-not-thrown", """class C { System.Exception M() { var e = new System.Exception(); return e; } }"""),
        ("csharp/exception-not-thrown", """class C { void M() { new System.Text.StringBuilder(); } }"""),

        // Throws that are caught, or in lambdas.
        ("csharp/finalizer-throws", """class C { ~C() { try { throw new System.InvalidOperationException(); } catch (System.InvalidOperationException) { } } }"""),
        ("csharp/finalizer-throws", """class C { ~C() { System.Action a = () => throw new System.InvalidOperationException(); } void M() { throw new System.InvalidOperationException(); } }"""),

        // Pure conditions, Trace.Assert.
        ("csharp/debug-assert-side-effect", """using System.Diagnostics; class C { void M(System.Collections.Generic.List<int> l) { Debug.Assert(l.Contains(1) && l.Count > 0); } }"""),
        ("csharp/debug-assert-side-effect", """using System.Diagnostics; class C { void M(System.Collections.Generic.List<int> l) { Trace.Assert(l.Remove(1)); } }"""),

        // Spaces at the join, not SQL.
        ("csharp/sql-missing-whitespace", """class C { string M() => "SELECT id FROM users " + "WHERE id = @id"; }"""),
        ("csharp/sql-missing-whitespace", """class C { string M() => "Hello" + "World"; }"""),

        // Zero, integers, NaN tests.
        ("csharp/float-equality", """class C { bool M(double a, int b, int c) => a == 0 || b == c || a != a || a == double.PositiveInfinity; }"""),
        ("csharp/float-equality", """class C { bool M(decimal a, decimal b) => a == b; }"""),

        // IsNaN, other members called NaN.
        ("csharp/nan-comparison", """class C { bool M(double d) => double.IsNaN(d); }"""),
        ("csharp/nan-comparison", """class N { public const int NaN = 0; } class C { bool M(int i) => i == N.NaN; }"""),

        // Results used, mutating calls, parsing for validation, materializing.
        ("csharp/ignored-return-value", """class C { string M(string s) { s = s.Trim(); return s; } }"""),
        ("csharp/ignored-return-value", """class C { void M(System.Collections.Generic.List<int> l) { l.Add(1); } }"""),
        ("csharp/ignored-return-value", """using System.Linq; class C { void M(string s, int[] a) { System.DateTime.Parse(s); a.Select(x => x).ToList(); } }"""),
        ("csharp/ignored-return-value", """class C { void M(System.Collections.Immutable.ImmutableArray<int>.Builder b) { b.Add(1); } }"""),

        // Counts used, ReadExactly.
        ("csharp/unchecked-stream-read", """class C { int M(System.IO.Stream s, byte[] b) => s.Read(b, 0, b.Length); }"""),
        ("csharp/unchecked-stream-read", """class C { void M(System.IO.Stream s, byte[] b) { s.ReadExactly(b); } }"""),
        ("csharp/unchecked-stream-read", """class C { void M(System.IO.TextReader r) { r.Read(); } }"""),

        // Private readonly objects, System.Threading.Lock.
        ("csharp/unsafe-lock-object", """class C { readonly object gate = new(); void M() { lock (gate) { } } }"""),
        ("csharp/unsafe-lock-object", """class C { static readonly System.Threading.Lock Gate = new(); void M() { lock (Gate) { } } }"""),

        // Released in finally, lock statements.
        ("csharp/unreleased-lock", """using System.Threading; class C { readonly object g = new(); void M() { Monitor.Enter(g); try { } finally { Monitor.Exit(g); } } }"""),
        ("csharp/unreleased-lock", """using System.Threading; class C { readonly ReaderWriterLockSlim l = new(); void M() { l.EnterReadLock(); try { } finally { l.ExitReadLock(); } } }"""),
        ("csharp/unreleased-lock", """class C { readonly object g = new(); void M(System.Threading.ManualResetEvent e) { lock (g) { } e.WaitOne(); } }"""),

        // Valid formats, escapes, unknown arrays.
        ("csharp/invalid-format-string", """class C { string M(int a, int b) => string.Format("{0} {{literal}} {1,5:N2}", a, b); }"""),
        ("csharp/invalid-format-string", """class C { string M(object[] args) => string.Format("{0} {1} {2}", args); }"""),
        ("csharp/invalid-format-string", """class C { void M() => System.Console.WriteLine("{0"); }"""),

        // Backing fields, base calls, conditional recursion.
        ("csharp/infinite-recursion", """class C { int count; public int Count { get => count; set => count = value; } }"""),
        ("csharp/infinite-recursion", """class C { int F(int n) { if (n <= 1) return 1; return n * F(n - 1); } }"""),
        ("csharp/infinite-recursion", """class B { public virtual void M() { } } class C : B { public override void M() { base.M(); } void N(int a) => N(a, 1); void N(int a, int b) { } }"""),

        // Both overridden, records, an Equals overload.
        ("csharp/equals-without-gethashcode", """class C { int x; public override bool Equals(object? o) => o is C c && c.x == x; public override int GetHashCode() => x; }"""),
        ("csharp/equals-without-gethashcode", """record R(int X) { public virtual bool Equals(R? other) => other is not null && other.X == X; public override int GetHashCode() => X; }"""),
        ("csharp/equals-without-gethashcode", """class C { public bool Equals(C? other) => other is not null; }"""),

        // Other Thread methods, other types.
        ("csharp/thread-suspend-resume", """class C { void M(System.Threading.Thread t) { t.Join(); } }"""),
        ("csharp/thread-suspend-resume", """class Job { public void Suspend() { } } class C { void M(Job j) { j.Suspend(); } }"""),

        // AddRef'd use, other methods.
        ("csharp/dangerous-get-handle", """class C { void M(Microsoft.Win32.SafeHandles.SafeFileHandle h) { var ok = false; h.DangerousAddRef(ref ok); try { System.Console.WriteLine(h.DangerousGetHandle()); } finally { if (ok) h.DangerousRelease(); } } }"""),
        ("csharp/dangerous-get-handle", """class C { bool M(Microsoft.Win32.SafeHandles.SafeFileHandle h) => h.IsInvalid; }"""),

        // Static, no initializer.
        ("csharp/thread-static-misuse", """class C { [System.ThreadStatic] static int count; }"""),

        // Completed tasks, async methods, other methods.
        ("csharp/unexpected-null-return", """using System.Threading.Tasks; class C { Task M() => Task.CompletedTask; async Task<string?> N() { await Task.Yield(); return null; } }"""),
        ("csharp/unexpected-null-return", """class C { string? M() => null; public override string ToString() => ""; }"""),

        // Different collections, strings.
        ("csharp/collection-passed-to-itself", """class C { void M(System.Collections.Generic.List<int> a, System.Collections.Generic.List<int> b) { a.AddRange(b); } }"""),
        ("csharp/collection-passed-to-itself", """class C { bool M(string s) => s.Contains(s); }"""),

        // Counts in range, variable counts.
        ("csharp/shift-out-of-range", """class C { long M(int x, long y, int n) => (x << 31) + (y >> 63) + (x << n); }"""),

        // Explicit casts, floating-point division, integer results.
        ("csharp/integer-division-to-float", """class C { double M(int a, int b) => (double)a / b; }"""),
        ("csharp/integer-division-to-float", """class C { int M(int a, int b) => a / b; }"""),
        ("csharp/integer-division-to-float", """class C { double M(int a, int b) => (double)(a / b); }"""),

        // Valid patterns, patterns that need their options, non-constant patterns.
        ("csharp/invalid-regex", """using System.Text.RegularExpressions; class C { bool M(string s, string p) => Regex.IsMatch(s, "[a-z]+") || Regex.IsMatch(s, p); }"""),
        ("csharp/invalid-regex", """using System.Text.RegularExpressions; class C { object M(RegexOptions o) => new Regex("a # comment (", o); }"""),

        // Reference types, Equals on values.
        ("csharp/value-type-reference-equals", """class C { bool M(object a, string b) => ReferenceEquals(a, b); }"""),
        ("csharp/value-type-reference-equals", """class C { bool M<T>(T a, T b) => ReferenceEquals(a, b); }"""),

        // Caller information last.
        ("csharp/caller-info-order", """using System.Runtime.CompilerServices; class C { void Log(string m, int level = 0, [CallerMemberName] string member = "", [CallerLineNumber] int line = 0) { } }"""),

        // Modern protocols, letting the OS choose.
        ("csharp/weak-tls-protocol", """using System.Security.Authentication; class C { SslProtocols M() => SslProtocols.Tls12 | SslProtocols.Tls13; SslProtocols N() => SslProtocols.None; }"""),
        ("csharp/weak-tls-protocol", """enum Mode { Default, Tls } class C { Mode M() => Mode.Tls; }"""),

        // Big enough keys, sizes not known.
        ("csharp/weak-crypto-key", """using System.Security.Cryptography; class C { RSA M() => RSA.Create(3072); void N(RSA r, int bits) { r.KeySize = bits; } }"""),
        ("csharp/weak-crypto-key", """using System.Security.Cryptography; class C { void M(Aes a) { a.KeySize = 128; } }"""),

        // Random salts, enough iterations.
        ("csharp/weak-password-hashing", """using System.Security.Cryptography; class C { byte[] M(string p) { var salt = RandomNumberGenerator.GetBytes(16); return Rfc2898DeriveBytes.Pbkdf2(p, salt, 600000, HashAlgorithmName.SHA256, 32); } }"""),
        ("csharp/weak-password-hashing", """using System.Security.Cryptography; class C { object M(string p, byte[] salt, int n) => new Rfc2898DeriveBytes(p, salt, n, HashAlgorithmName.SHA256); }"""),

        // Random IVs, decryption with the sender's IV.
        ("csharp/predictable-iv", """using System.Security.Cryptography; class C { void M(Aes aes) { aes.GenerateIV(); aes.IV = RandomNumberGenerator.GetBytes(16); } }"""),
        ("csharp/predictable-iv", """using System.Security.Cryptography; class C { static readonly byte[] Iv = new byte[] { 1, 2 }; ICryptoTransform M(Aes aes, byte[] key) => aes.CreateDecryptor(key, Iv); }"""),

        // Keys from configuration.
        ("csharp/hardcoded-signing-key", """class C { object M(string configured) => new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(configured)); }"""),
        ("csharp/hardcoded-signing-key", """using System.Security.Cryptography; class C { object M(byte[] key) => new HMACSHA256(key); }"""),

        // HTTPS, local addresses, XML namespaces.
        ("csharp/cleartext-protocol", """class C { System.Uri M() => new System.Uri("https://api.company.io/v1"); System.Uri N() => new System.Uri("http://localhost:5080/"); }"""),
        ("csharp/cleartext-protocol", """class C { string Ns = "http://www.w3.org/2000/svg"; void M(System.Net.Mail.SmtpClient s) { s.EnableSsl = true; } }"""),

        // Random names.
        ("csharp/insecure-temp-file", """class C { string M() => System.IO.Path.Combine(System.IO.Path.GetTempPath(), System.IO.Path.GetRandomFileName()); }"""),

        // Secure binds, comparisons.
        ("csharp/unauthenticated-ldap", """using System.DirectoryServices; class C { object M(string path) => new DirectoryEntry(path, "u", "p", AuthenticationTypes.Secure); bool N(DirectoryEntry e) => e.AuthenticationType == AuthenticationTypes.None; }"""),

        // Owner-only modes, testing a mode, denying Everyone.
        ("csharp/world-accessible-file", """using System.IO; class C { void M(string p) { File.SetUnixFileMode(p, UnixFileMode.UserRead | UnixFileMode.UserWrite); } bool N(UnixFileMode m) => (m & UnixFileMode.OtherWrite) != 0; }"""),
        ("csharp/world-accessible-file", """using System.Security.AccessControl; class C { object M() => new FileSystemAccessRule("Everyone", FileSystemRights.Write, AccessControlType.Deny); }"""),

        // Abstract API classes, using an algorithm.
        ("csharp/custom-crypto", """using System.Security.Cryptography; abstract class MyHash : HashAlgorithm { } class C { byte[] M(byte[] d) => SHA256.HashData(d); }"""),

        // Safe code.
        ("csharp/unsafe-code", """class C { void M(System.Span<byte> s) { s[0] = 1; } }"""),

        // Passwords set, local servers, integrated security.
        ("csharp/empty-database-password", """class C { string M() => "Server=localhost;Database=app;User Id=sa;Password=;"; }"""),
        ("csharp/empty-database-password", """class C { string M() => "Server=db.prod.internal;Database=app;Integrated Security=true;Password=;"; }"""),

        // Code smells near-misses
        ("csharp/empty-statement", """class C { void M(bool b) { if (b) { System.Console.WriteLine(); } } }"""),

        ("csharp/redundant-boolean-literal", """class C { bool M(bool? x) => x == true; }"""),
        ("csharp/redundant-boolean-literal", """class C { int M(bool x) => x ? 1 : 0; }"""),

        ("csharp/collapsible-if", """class C { void M(bool a, bool b) { if (a) { if (b) { System.Console.WriteLine(); } else { System.Console.WriteLine(); } } } }"""),
        ("csharp/collapsible-if", """class C { void M(bool a, bool b) { if (a && b) { System.Console.WriteLine(); } } }"""),

        ("csharp/inverted-boolean-check", """class C { bool M(double a, double b) => !(a < b); }"""),
        ("csharp/inverted-boolean-check", """class C { bool M(bool a, bool b) => !(a && b); }"""),

        ("csharp/useless-catch", """class C { void M() { try { System.Console.WriteLine(); } catch (System.Exception ex) { System.Console.WriteLine(ex); throw; } } }"""),
        ("csharp/useless-catch", """class C { void M() { try { System.Console.WriteLine(); } catch (System.Exception ex) when (ex.Message.Length > 0) { throw; } } }"""),

        ("csharp/empty-method", """class C { void M() { /* intentionally empty */ } protected virtual void V() { } }"""),
        ("csharp/empty-method", """interface I { void M(); } class C : I { public void M() { } }"""),

        ("csharp/abstract-public-constructor", """abstract class C { protected C() { } }"""),

        ("csharp/utility-class-constructor", """static class Helper { public static int Add(int a, int b) => a + b; }"""),
        ("csharp/utility-class-constructor", """class Helper { private Helper() { } public static int Add(int a, int b) => a + b; }"""),

        ("csharp/non-flags-enum-bitwise", """[System.Flags] enum Perms { Read = 1, Write = 2 } class C { Perms M(Perms a, Perms b) => a | b; }"""),

        ("csharp/redundant-jump", """class C { void M(bool b) { if (b) return; System.Console.WriteLine(); } }"""),
        ("csharp/redundant-jump", """class C { void M(int[] xs) { foreach (var x in xs) { if (x < 0) continue; System.Console.WriteLine(x); } } }"""),

        ("csharp/default-field-initializer", """class C { const int Max = 0; int _count = 1; readonly int _ro = 0; }"""),

        ("csharp/too-many-parameters", """class C { void M(int a, int b, int c, int d, int e, int f, int g) { } }"""),
        ("csharp/too-many-parameters", """record R(int a, int b, int c, int d, int e, int f, int g, int h);"""),
    ];
}
