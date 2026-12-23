namespace Lydius.Rules.CSharp.Tests;

/// <summary>Cases for the rules that cover the SonarQube rules Lydius lacked (ADR 0079).</summary>
public sealed partial class RuleTests
{
    private static readonly (string Rule, string[] Snippets)[] SonarQubePositives =
    [
        ("csharp/dropped-object",
        [
            "class C { void M() { new System.Text.StringBuilder(); } }",
            "class C { void M() { new System.Collections.Generic.List<int>(); } }",
        ]),

        ("csharp/delegate-subtraction",
        [
            "using System; class C { Action? M(Action a, Action b, Action c) => (a + b + c) - (a + c); }",
        ]),

        ("csharp/base-object-identity",
        [
            "class C { int a; public override int GetHashCode() => a ^ base.GetHashCode(); public override bool Equals(object? o) => o is C c && c.a == a; }",
            "class C { int a; public override bool Equals(object? o) { if (o is C c && c.a == a) { return true; } return base.Equals(o); } public override int GetHashCode() => a; }",
        ]),

        ("csharp/static-field-order",
        [
            "class C { static int a = b + 1; static int b = 2; }",
            "class C { static readonly int[] All = { First }; static readonly int First = 4; }",
        ]),

        ("csharp/datetime-primary-key",
        [
            "using System; class E { [Key] public DateTime Created { get; set; } }",
            "class E { [System.ComponentModel.DataAnnotations.Key] public System.DateTimeOffset At { get; set; } }",
        ]),

        ("csharp/uninstantiable-class",
        [
            "class C { private C() { } public int X { get; set; } }",
        ]),

        ("csharp/redundant-collection-copy",
        [
            "class C { void M(string s) { foreach (var c in s.ToCharArray()) { System.Console.WriteLine(c); } } }",
            "using System.Linq; class C { void M(int[] a) { foreach (var c in a.ToArray()) { System.Console.WriteLine(c); } } }",
        ]),

        ("csharp/optional-argument-not-passed-to-base",
        [
            "class B { public virtual void M(int a = 1) { } } class C : B { public override void M(int a = 1) { System.Console.WriteLine(a); base.M(); } }",
        ]),

        ("csharp/pure-void-method",
        [
            "class C { [System.Diagnostics.Contracts.Pure] public void M() { } }",
        ]),

        ("csharp/mutable-public-field",
        [
            "class C { public static int Count = 1; }",
            "class C { public static readonly int[] Sizes = { 1, 2 }; }",
            """using System.Collections.Generic; class C { public static readonly List<string> Names = new() { "a" }; }""",
        ]),

        ("csharp/command-from-path",
        [
            """using System.Diagnostics; class C { void M() { Process.Start("git", "status"); } }""",
        ]),

        ("csharp/accessor-of-another-field",
        [
            "class C { int width, height; public int Width { get => width; set => width = value; } public int Height { get { return width; } set { height = value; } } }",
            "class C { int _a; int _b; public int A { get => _a; set => _b = value; } public int B { get => _b; set => _b = value; } }",
        ]),

        ("csharp/public-writable-directory",
        [
            """class C { string M() => "/tmp/export.csv"; }""",
            """class C { string M() => @"C:\Windows\Temp\out.log"; }""",
        ]),

        ("csharp/xml-signature-key",
        [
            "using System.Security.Cryptography.Xml; class C { bool M(System.Xml.XmlDocument d) { SignedXml s = new SignedXml(d); return s.CheckSignature(); } }",
        ]),

        ("csharp/invalid-log-template",
        [
            """class C { void M(Microsoft.Extensions.Logging.ILogger logger, int id) { logger.LogInformation("Order {Id saved", id); } }""",
            """class C { void M(Microsoft.Extensions.Logging.ILogger logger, int id) { logger.LogWarning("Order {} saved", id); } }""",
        ]),

        ("csharp/duplicate-log-placeholder",
        [
            """class C { void M(Microsoft.Extensions.Logging.ILogger logger, int a, int b) { logger.LogInformation("From {Id} to {Id}", a, b); } }""",
        ]),

        ("csharp/log-template-not-constant",
        [
            """class C { void M(Microsoft.Extensions.Logging.ILogger logger, int id) { logger.LogInformation($"Order {id}"); } }""",
            """class C { void M(Microsoft.Extensions.Logging.ILogger logger, int id) { logger.LogError("Order " + id); } }""",
        ]),

        ("csharp/log-placeholder-order",
        [
            """class C { void M(Microsoft.Extensions.Logging.ILogger logger, int id, string name) { logger.LogInformation("{Id} is {Name}", name, id); } }""",
        ]),

        ("csharp/exception-not-logged",
        [
            """class C { void M(Microsoft.Extensions.Logging.ILogger logger) { try { N(); } catch (System.Exception ex) { logger.LogError("Failed: {Message}", ex.Message); } } void N() { } }""",
            """class C { void M(Microsoft.Extensions.Logging.ILogger logger) { try { N(); } catch { logger.LogError("Failed"); } } void N() { } }""",
        ]),

        ("csharp/js-invokable-not-public",
        [
            "class C { [JSInvokable] void Refresh() { } }",
        ]),

        ("csharp/unsupported-query-parameter-type",
        [
            "class P { [SupplyParameterFromQuery] public System.TimeSpan Length { get; set; } }",
        ]),

        ("csharp/backslash-in-route",
        [
            """[Microsoft.AspNetCore.Mvc.Route(@"api\orders")] class C { }""",
        ]),

        ("csharp/permissive-csp",
        [
            """class C { void M(Microsoft.AspNetCore.Http.HttpResponse r) { r.Headers["Content-Security-Policy"] = "default-src 'self'; script-src 'self' 'unsafe-inline'"; } }""",
            """class C { const string Csp = "default-src *"; }""",
        ]),

        ("csharp/mismatched-lock-release",
        [
            "class C { System.Threading.ReaderWriterLockSlim l = new(); void M() { l.EnterReadLock(); try { } finally { l.ExitWriteLock(); } } }",
        ]),

        ("csharp/several-key-attributes",
        [
            "class E { [Key] public int A { get; set; } [Key] public int B { get; set; } }",
        ]),

        ("csharp/default-value-evaluated-once",
        [
            "class C { void M(dynamic p) { p.HasDefaultValue(System.DateTime.UtcNow); } }",
            "class C { void M(dynamic p) { p.HasDefaultValue(System.Guid.NewGuid()); } }",
        ]),

        ("csharp/cancellation-token-not-passed",
        [
            "using System.Threading; using System.Threading.Tasks; class C { async Task M(CancellationToken ct) { await Task.Delay(10); } }",
            "using System.Threading; using System.Threading.Tasks; class C { Task N(int a, CancellationToken ct = default) => Task.CompletedTask; async Task M(CancellationToken ct) { await N(1); } }",
        ]),

        ("csharp/parameter-overwritten",
        [
            "class C { int M(int a) { a = 3; return a; } }",
            "class C { void M() { try { } catch (System.Exception e) { e = new System.Exception(); throw e; } } }",
        ]),

        ("csharp/hardcoded-ip",
        [
            """class C { string Host = "10.20.30.40"; }""",
        ]),

        ("csharp/type-naming",
        [
            "class my_type { }",
            "enum color { Red }",
        ]),

        ("csharp/member-naming",
        [
            "class C { void doIt() { } }",
            "class C { int My_Value { get; set; } }",
        ]),

        ("csharp/type-suffix",
        [
            "class BadThing : System.Exception { }",
            "enum ColorEnum { Red }",
        ]),

        ("csharp/async-suffix",
        [
            "using System.Threading.Tasks; class C { Task Load() => Task.CompletedTask; }",
            "class C { void LoadAsync() { } }",
        ]),

        ("csharp/override-default-changed",
        [
            "class B { public virtual void M(int a = 1) { } } class C : B { public override void M(int a = 2) { } }",
            "interface I { void M(int a = 1); } class C : I { public void M(int a = 5) { } }",
        ]),

        ("csharp/console-output",
        [
            """class C { void M() { System.Console.WriteLine("x"); } }""",
            """class C { void M() { System.Diagnostics.Trace.Write("x"); } }""",
        ]),

        ("csharp/file-too-long",
        [
            "class C { }\n\n\n\n\n\n\n\n\n\n" + string.Concat(Enumerable.Repeat("\n", 1100)) + "",
        ]),

        ("csharp/method-too-long",
        [
            "class C { void M() {" + string.Concat(Enumerable.Repeat("\n", 1100)) + " } }",
        ]),

        ("csharp/complex-condition",
        [
            "class C { bool M(bool a, bool b, bool c, bool d, bool e) => a && b || c && d || e; }",
        ]),

        ("csharp/deep-nesting",
        [
            """class C { void M(bool a) { if (a) { while (a) { foreach (var x in "a") { if (x == 'b') { a = false; } } } } } }""",
        ]),

        ("csharp/deep-inheritance",
        [
            "class A { } class B : A { } class C : B { } class D : C { } class E : D { } class F : E { } class G : F { }",
        ]),

        ("csharp/too-many-type-parameters",
        [
            "class C<A, B, D, E> { }",
        ]),

        ("csharp/too-many-switch-cases",
        [
            "class C { void M(int a) { switch (a) { " + string.Concat(Enumerable.Range(1, 40).Select(i => $"case {i}: break; ")) + " } } }",
        ]),

        ("csharp/long-switch-case",
        [
            "class C { void M(int a) { switch (a) { case 1:" + string.Concat(Enumerable.Repeat("\n", 1100)) + " break; } } }",
        ]),

        ("csharp/duplicate-string-literal",
        [
            """class C { string[] M() => new[] { "hello", "hello", "hello", "hello" }; }""",
        ]),

        ("csharp/public-field",
        [
            "class C { public int Count; }",
        ]),

        ("csharp/redundant-parentheses",
        [
            "class C { int M(int a) => ((a + 1)) * 2; }",
        ]),

        ("csharp/shadowed-field",
        [
            "class C { int count; int M() { var count = 1; return count; } }",
        ]),

        ("csharp/general-exception-thrown",
        [
            """class C { void M() { throw new System.Exception("x"); } }""",
            "class C { int M(int? a) => a ?? throw new System.NullReferenceException(); }",
        ]),

        ("csharp/assignment-in-expression",
        [
            "class C { void M(bool a, bool b) { if (a = b) { } } }",
            "class C { void M(int a) { System.Console.WriteLine(a = 3); } }",
        ]),

        ("csharp/obsolete-without-explanation",
        [
            "class C { [System.Obsolete] void M() { } }",
        ]),

        ("csharp/unused-private-member",
        [
            "class C { void Unused() { } public void M() { } }",
            "class C { private int unused; public void M() { } }",
            "public class C { private class Nested { public Nested() { } } }",
        ]),

        ("csharp/unread-private-field",
        [
            "class C { private int total; public void M() { total = 3; } }",
            """class C { private readonly string name; public C(string name) { this.name = name + "a"; } }""",
        ]),

        ("csharp/unused-local",
        [
            "class C { void M() { var a = 1; } }",
        ]),

        ("csharp/unused-parameter",
        [
            "class C { public int M() => N(1, 2); private int N(int a, int b) { return a; } }",
        ]),

        ("csharp/unused-type-parameter",
        [
            "class C { int M<T>(int a) { return a; } }",
            "class C<T> { int a; }",
        ]),

        ("csharp/exit-call",
        [
            "class C { void M() { System.Environment.Exit(1); } }",
        ]),

        ("csharp/count-instead-of-any",
        [
            "using System.Linq; using System.Collections.Generic; class C { bool M(IEnumerable<int> e) => e.Count() > 0; }",
            "using System.Linq; using System.Collections.Generic; class C { bool M(IEnumerable<int> e) => 0 == e.Where(x => x > 1).Count(); }",
        ]),

        ("csharp/throw-in-finally",
        [
            "class C { void M() { try { } finally { throw new System.InvalidOperationException(); } } }",
        ]),

        ("csharp/null-collection-returned",
        [
            "class C { int[] M() { return null; } }",
            "using System.Collections.Generic; class C { List<int> M() => null; }",
        ]),

        ("csharp/useless-override",
        [
            "class D : B { public override void M(int a) { base.M(a); } } class B { public virtual void M(int a) { } }",
        ]),

        ("csharp/nested-block",
        [
            "class C { void M() { { M(); } } }",
        ]),

        ("csharp/gc-collect",
        [
            "class C { void M() { System.GC.Collect(); } }",
        ]),

        ("csharp/commented-out-code",
        [
            "class C { void M() {\n// var a = Load(1);\n} }",
            "class C { void M() {\n/* total = total + 1;\n Save(total); */\n} }",
        ]),

        ("csharp/for-as-while",
        [
            "class C { void M(int a) { for (; a > 0;) { a--; } } }",
        ]),

        ("csharp/loop-counter-changed",
        [
            "class C { void M() { for (var i = 0; i < 9; i++) { if (i == 3) { i = 5; } } } }",
        ]),

        ("csharp/ignored-test",
        [
            "class C { [TestMethod, Ignore] public void M() { } }",
        ]),

        ("csharp/string-concatenation-in-loop",
        [
            """class C { string M(string[] a) { var s = ""; foreach (var x in a) { s += x; } return s; } }""",
            """class C { string M(string[] a) { var s = ""; foreach (var x in a) { s = s + x; } return s; } }""",
        ]),

        ("csharp/null-reference-caught",
        [
            "class C { void M() { try { M(); } catch (System.NullReferenceException) { throw; } } }",
        ]),

        ("csharp/reference-equality",
        [
            "class V { public override bool Equals(object? o) => true; public override int GetHashCode() => 1; } class C { bool M(V a, V b) => a == b; }",
        ]),

        ("csharp/virtual-call-in-constructor",
        [
            "class C { public C() { Init(); } protected virtual void Init() { } }",
        ]),

        ("csharp/redundant-tostring",
        [
            "class C { string M(string s) => s.ToString(); }",
        ]),

        ("csharp/duplicate-branch",
        [
            "class C { void M(int a) { if (a == 1) { N(1); N(2); } else if (a == 2) { N(3); } else { N(1); N(2); } } void N(int a) { } }",
            "class C { void M(int a) { switch (a) { case 1: N(1); N(2); break; case 2: N(1); N(2); break; default: break; } } void N(int a) { } }",
        ]),

        ("csharp/redundant-cast",
        [
            "class C { int M(int a) => (int)a; }",
        ]),

        ("csharp/redundant-base-type",
        [
            "class C : object { }",
            "enum E : int { A }",
        ]),

        ("csharp/empty-class",
        [
            "class C { }",
        ]),

        ("csharp/log-and-rethrow",
        [
            """class C { void M(ILogger logger) { try { } catch (System.Exception e) { logger.LogError(e, "x"); throw; } } }""",
        ]),

        ("csharp/protected-in-sealed",
        [
            "sealed class C { protected int a; }",
        ]),

        ("csharp/misleading-exception-name",
        [
            "class PaymentException { }",
        ]),

        ("csharp/non-short-circuit",
        [
            "class C { bool M(string? s) => s != null & s!.Length > 1; }",
        ]),

        ("csharp/modulus-equality",
        [
            "class C { bool M(int a) => a % 2 == 1; }",
        ]),

        ("csharp/pointless-comparison",
        [
            "class C { bool M(uint a) => a >= 0; }",
            "class C { bool M(byte a) => a < 0; }",
        ]),

        ("csharp/roundabout-type-check",
        [
            "class C { bool M(object o) => typeof(string).IsAssignableFrom(o.GetType()); }",
            "class C { bool M(object o) => typeof(string).IsInstanceOfType(o); }",
            "class C { object M(System.Type t) => t.GetType(); }",
        ]),

        ("csharp/catch-all",
        [
            "class C { void M() { try { M(); } catch (System.Exception e) { N(e); } } void N(object o) { } }",
        ]),

        ("csharp/swapped-arguments",
        [
            "class C { void Resize(int width, int height) { } void M(int width, int height) { Resize(height, width); } }",
        ]),

        ("csharp/virtual-event",
        [
            "class C { public virtual event System.EventHandler? E; }",
        ]),

        ("csharp/trivial-property",
        [
            "class C { int a; public int A { get { return a; } set { a = value; } } }",
        ]),

        ("csharp/could-be-static",
        [
            "class C { int M(int a) { return a + 1; } }",
        ]),

        ("csharp/collection-copied-by-property",
        [
            "using System.Linq; class C { int[] a = []; public int[] A => a.ToArray(); }",
        ]),

        ("csharp/throwing-getter",
        [
            """class C { public int A { get { throw new System.ArgumentException("x"); } } }""",
        ]),

        ("csharp/write-only-property",
        [
            "class C { int a; public int A { set { a = value; } } }",
        ]),

        ("csharp/useless-bit-operation",
        [
            "class C { int M(int a) => a | 0; }",
            "class C { int M(int a) => a & -1; }",
        ]),

        ("csharp/control-character-in-literal",
        [
            "class C { string M() => \"a\tb\"; }\n",
        ]),

        ("csharp/misleading-indentation",
        [
            "class C { void M(bool a) {\n    if (a)\n        N(1);\n        N(2);\n} void N(int a) { } }",
        ]),

        ("csharp/index-of-positive",
        [
            "class C { bool M(string s) => s.IndexOf('a') > 0; }",
        ]),

        ("csharp/static-written-by-instance",
        [
            "class C { static int count; void M() { count++; } }",
            "class C { static int count; public C() { count = 0; } }",
        ]),

        ("csharp/test-without-assertion",
        [
            "class C { [Fact] public void M() { N(); } void N() { } }",
        ]),

        ("csharp/test-class-without-tests",
        [
            "[TestClass] class C { public void M() { } }",
        ]),

        ("csharp/constant-assertion",
        [
            "class C { [Fact] public void M() { Assert.True(true); } }",
            "class C { [Fact] public void M(bool a) { Assert.Equal(true, a); } }",
        ]),

        ("csharp/repeated-condition",
        [
            "class C { void M(int a) { if (a == 1) { N(); } if (a == 1) { N(); } } void N() { } }",
        ]),

        ("csharp/sleep-in-test",
        [
            "class C { [Fact] public void M() { System.Threading.Thread.Sleep(100); } }",
        ]),

        ("csharp/field-could-be-readonly",
        [
            "class C { private int a; public C(int a) { this.a = a; } public int A => a; }",
            """class C { private string b = "x"; public string B => b; }""",
        ]),

        ("csharp/dispose-without-interface",
        [
            "class C { public void Dispose() { } }",
        ]),

        ("csharp/incomplete-assertion",
        [
            "class C { [Fact] public void M(int a) { a.Should(); } }",
            "class C { [Fact] public void M(int a) { Check.That(a); } }",
        ]),

        ("csharp/roundabout-linq",
        [
            "using System.Linq; class C { bool M(int[] a) => a.Where(x => x > 1).Any(); }",
            "using System.Linq; class C { int M(int[] a) => a.Where(x => x > 1).First(); }",
        ]),

        ("csharp/reflection-of-private-members",
        [
            """using System.Reflection; class C { object? M(System.Type t) => t.GetField("a", BindingFlags.NonPublic | BindingFlags.Instance); }""",
        ]),

        ("csharp/type-test-on-this",
        [
            "class C { bool M() => this is D; } class D : C { }",
            "class C { bool M() => this is D d && d.X; } class D : C { public bool X; }",
        ]),

        ("csharp/unused-stringbuilder",
        [
            """class C { void M() { var sb = new System.Text.StringBuilder(); sb.Append("a").Append("b"); } }""",
        ]),

        ("csharp/repeated-order-by",
        [
            "using System.Linq; class C { object M(string[] a) => a.OrderBy(x => x.Length).OrderBy(x => x); }",
        ]),

        ("csharp/missing-configure-await",
        [
            "using System.Threading.Tasks; class C { async Task M(Task t) { await t; } }",
        ]),

        ("csharp/foreach-hidden-cast",
        [
            "using System.Collections.Generic; class A { } class B : A { } class C { void M(List<A> l) { foreach (B b in l) { b.ToString(); } } }",
        ]),

        ("csharp/shadowed-outer-member",
        [
            "class O { static int Max = 1; class I { int Max = 2; } }",
        ]),

        ("csharp/caller-info-argument",
        [
            """using System.Runtime.CompilerServices; class C { void L(string m, [CallerMemberName] string c = "") { } void M() { L("x", "M"); } }""",
        ]),

        ("csharp/ignored-setter-value",
        [
            "class C { int a; public int A { get => a; set { a = 1; } } }",
        ]),

        ("csharp/unused-return-value",
        [
            "class C { public void M() { N(); } private int N() { return 1; } }",
        ]),

        ("csharp/duplicate-cast",
        [
            "class C { int M(object o) { if (o is string) { return ((string)o).Length; } return 0; } }",
        ]),

        ("csharp/redundant-constructor",
        [
            "class C { public C() { } }",
            "class C { int a; public C(int a) : base() { this.a = a; } }",
        ]),

        ("csharp/default-argument",
        [
            "class C { void N(int a = 1) { } void M() { N(1); } }",
        ]),

        ("csharp/empty-string-comparison",
        [
            """class C { bool M(string s) => s == ""; }""",
            "class C { bool M(string s) => s.Equals(string.Empty); }",
        ]),

        ("csharp/private-class-not-sealed",
        [
            "class O { private class I { } }",
        ]),

        ("csharp/empty-namespace",
        [
            "namespace N { }",
        ]),

        ("csharp/params-changed-in-override",
        [
            "class B { public virtual void M(params int[] a) { } } class C : B { public override void M(int[] a) { } }",
        ]),

        ("csharp/event-never-raised",
        [
            "class C { public event System.EventHandler? E; }",
        ]),

        ("csharp/could-be-const",
        [
            "class C { static readonly int Max = 3; int M() => Max; }",
        ]),

        ("csharp/this-escapes-constructor",
        [
            "class C { public C(System.Collections.Generic.List<C> all) { all.Add(this); } }",
        ]),

        ("csharp/constant-method",
        [
            "class C { static int Max() => 3; }",
        ]),

        ("csharp/swapped-assertion-arguments",
        [
            "class C { [Fact] public void M(int a) { Assert.Equal(a, 3); } }",
        ]),

        ("csharp/logger-of-another-class",
        [
            "class A { } class C { public C(ILogger<A> logger) { } }",
        ]),

        ("csharp/expected-exception-attribute",
        [
            "class C { [TestMethod, ExpectedException(typeof(System.Exception))] public void M() { } }",
        ]),

        ("csharp/invalid-test-signature",
        [
            "class C { [Fact] void M() { } }",
            "class C { [Fact] public async void M() { await System.Threading.Tasks.Task.Yield(); } }",
        ]),

        ("csharp/check-before-same-assignment",
        [
            "class C { int a; void M(int b) { if (a != b) { a = b; } } }",
        ]),

        ("csharp/rethrow-loses-stack",
        [
            "class C { void M() { try { M(); } catch (System.Exception e) { System.Console.WriteLine(e); throw e; } } }",
        ]),

        ("csharp/redundant-default-case",
        [
            "class C { void M(int a) { switch (a) { case 1: M(2); break; default: break; } } }",
            "class C { void M(int a) { switch (a) { case 1: M(2); break; case 2: default: M(3); break; } } }",
        ]),

        ("csharp/not-implemented",
        [
            "class C { void M() => throw new System.NotImplementedException(); }",
        ]),

        ("csharp/hidden-exception-type",
        [
            "class ShopException : System.Exception { }",
        ]),

        ("csharp/equality-operator-on-class",
        [
            "class C { public static bool operator ==(C a, C b) => true; public static bool operator !=(C a, C b) => false; }",
        ]),

        ("csharp/unexpected-throw",
        [
            "class C { public override string ToString() { throw new System.InvalidOperationException(); } }",
            "class C { static C() { throw new System.InvalidOperationException(); } }",
        ]),

        ("csharp/redundant-params-array",
        [
            "class C { void N(params int[] a) { } void M() { N(new[] { 1, 2 }); } }",
        ]),

        ("csharp/empty-finalizer",
        [
            "class C { ~C() { } }",
        ]),

        ("csharp/assembly-load-from",
        [
            "class C { object M(string p) => System.Reflection.Assembly.LoadFrom(p); }",
        ]),

        ("csharp/equals-without-iequatable",
        [
            "class C { public bool Equals(C other) => true; }",
        ]),

        ("csharp/wrong-argument-name",
        [
            """class C { void M(string name) { if (name == null) { throw new System.ArgumentNullException("nome"); } } }""",
            """class C { void M(string name) { throw new System.ArgumentNullException("The name is missing"); } }""",
        ]),

        ("csharp/irregular-digit-groups",
        [
            "class C { int a = 1_00_000; }",
            "class C { int a = 1000_000; }",
        ]),

        ("csharp/exposed-list",
        [
            "using System.Collections.Generic; public class C { public List<int> A { get; set; } = new(); }",
            "using System.Collections.Generic; public class C { public List<int> M() => new(); }",
        ]),

        ("csharp/joined-conditionals",
        [
            "class C { void M(int a) {\nif (a == 1) {\na = 2;\n} if (a == 2) {\na = 3;\n}\n} }",
        ]),

        ("csharp/attribute-without-usage",
        [
            "class MyAttribute : System.Attribute { }",
        ]),

        ("csharp/missing-braces",
        [
            "class C { void M(bool a) { if (a) M(false); } }",
        ]),

        ("csharp/else-if-without-else",
        [
            "class C { void M(int a) { if (a == 1) { a = 2; } else if (a == 2) { a = 3; } } }",
        ]),

        ("csharp/switch-without-default",
        [
            "class C { void M(int a) { switch (a) { case 1: M(2); break; } } }",
        ]),

        ("csharp/small-switch",
        [
            "class C { void M(int a) { switch (a) { case 1: M(2); break; default: M(3); break; } } }",
        ]),

        ("csharp/nested-switch",
        [
            "class C { void M(int a, int b) { switch (a) { case 1: switch (b) { case 2: break; } break; } } }",
        ]),

        ("csharp/several-declarations",
        [
            "class C { int a, b; }",
        ]),

        ("csharp/increment-in-expression",
        [
            "class C { int M(int a, int b) => a++ + b; }",
        ]),

        ("csharp/hardcoded-uri",
        [
            """class C { string baseUrl = "https://api.shop.example/v1"; }""",
        ]),

        ("csharp/comparable-without-operators",
        [
            "class C : System.IComparable<C> { public int CompareTo(C? o) => 0; }",
        ]),

        ("csharp/flags-zero-name",
        [
            "[System.Flags] enum E { Nothing = 0, A = 1 }",
        ]),

        ("csharp/static-in-generic-type",
        [
            "class C<T> { static int count; int M() => count++; }",
        ]),

        ("csharp/dispose-pattern",
        [
            "class C : System.IDisposable { public void Dispose() { } }",
        ]),

        ("csharp/empty-interface",
        [
            "interface I { }",
        ]),

        ("csharp/unsealed-equatable",
        [
            "class C : System.IEquatable<C> { public bool Equals(C? o) => true; }",
        ]),

        ("csharp/unsealed-attribute",
        [
            "class MyAttribute : System.Attribute { }",
        ]),

        ("csharp/missing-string-comparison",
        [
            """class C { bool M(string s) => s.StartsWith("a"); }""",
            "class C { string M(string s) => s.ToUpper(); }",
        ]),

        ("csharp/parse-without-culture",
        [
            "class C { System.DateTime M(string s) => System.DateTime.Parse(s); }",
        ]),

        ("csharp/local-time-stored",
        [
            "class C { System.DateTime M() => System.DateTime.Now; }",
        ]),

        ("csharp/datetime-without-kind",
        [
            "class C { System.DateTime M() => new System.DateTime(2024, 1, 2); }",
        ]),

        ("csharp/overloads-apart",
        [
            "class C { void M() { } void N() { } void M(int a) { } }",
        ]),

        ("csharp/identical-methods",
        [
            "class C { int M(int a) { a = a * 2; return a; } int N(int a) { a = a * 2; return a; } }",
        ]),

        ("csharp/null-check-with-is",
        [
            "class C { bool M(object? o) => o != null && o is string; }",
        ]),

        ("csharp/null-event-arguments",
        [
            "class C { event System.EventHandler? E; void M() { E?.Invoke(this, null!); E?.Invoke(null, System.EventArgs.Empty); } }",
        ]),

        ("csharp/extension-on-object",
        [
            "static class C { public static int M(this object o) => 1; }",
        ]),

        ("csharp/late-iterator-check",
        [
            "using System.Collections.Generic; class C { public IEnumerable<int> M(string s) { if (s == null) { throw new System.ArgumentNullException(nameof(s)); } yield return 1; } }",
            "using System.Collections.Generic; class C { public IEnumerable<int> M(string s) { System.ArgumentNullException.ThrowIfNull(s); yield return 1; } }",
        ]),

        ("csharp/late-async-check",
        [
            "using System.Threading.Tasks; class C { public async Task M(string s) { System.ArgumentNullException.ThrowIfNull(s); await Task.Yield(); } }",
        ]),

        ("csharp/default-case-in-the-middle",
        [
            "class C { void M(int a) { switch (a) { case 1: M(1); break; default: M(2); break; case 3: M(3); break; } } }",
        ]),

        ("csharp/debugger-display-member",
        [
            """[System.Diagnostics.DebuggerDisplay("{Nmae}")] class C { public string Name => ""; }""",
        ]),

        ("csharp/empty-guid-creation",
        [
            "class C { System.Guid M() => new System.Guid(); }",
        ]),

        ("csharp/substring-before-search",
        [
            "class C { int M(string s) => s.Substring(3).IndexOf('a'); }",
        ]),

        ("csharp/empty-comment",
        [
            "class C {\n//\nint a; }",
            "class C { /* */ int a; }",
        ]),

        ("csharp/value-task-misuse",
        [
            "using System.Threading.Tasks; class C { int M() => N().Result; ValueTask<int> N() => new(1); }",
            "using System.Threading.Tasks; class C { async Task M() { var t = N(); await t; await t; } ValueTask<int> N() => new(1); }",
        ]),

        ("csharp/clock-for-timing",
        [
            "using System; class C { TimeSpan M() { var start = DateTime.UtcNow; N(); return DateTime.UtcNow - start; } void N() { } }",
        ]),

        ("csharp/unix-epoch",
        [
            "class C { System.DateTime M() => new System.DateTime(1970, 1, 1, 0, 0, 0, System.DateTimeKind.Utc); }",
        ]),

        ("csharp/list-method",
        [
            "using System.Linq; using System.Collections.Generic; class C { bool M(List<int> l) => l.Any(x => x > 1); }",
        ]),

        ("csharp/filter-after-sort",
        [
            "using System.Linq; class C { object M(int[] a) => a.OrderBy(x => x).Where(x => x > 1); }",
        ]),

        ("csharp/linq-instead-of-index",
        [
            "using System.Linq; class C { int M(int[] a) => a.First(); }",
        ]),

        ("csharp/sorted-set-min-max",
        [
            "using System.Linq; class C { int M(System.Collections.Generic.SortedSet<int> s) => s.Min(); }",
        ]),

        ("csharp/single-character-string",
        [
            """class C { bool M(string s) => s.StartsWith("a"); }""",
        ]),

        ("csharp/captured-dictionary-key",
        [
            "using System.Collections.Concurrent; class C { int M(ConcurrentDictionary<string, int> d, string k) => d.GetOrAdd(k, _ => k.Length); }",
        ]),

        ("csharp/linked-list-ends",
        [
            "using System.Linq; class C { int M(System.Collections.Generic.LinkedList<int> l) => l.Last(); }",
        ]),

        ("csharp/any-instead-of-contains",
        [
            "using System.Linq; class C { bool M(int[] a, int v) => a.Any(x => x == v); }",
        ]),

        ("csharp/absolute-action-route",
        [
            """[Route("api/orders")] class OrdersController { [HttpGet("/list")] public int List() => 1; }""",
        ]),

        ("csharp/api-controller-base",
        [
            "[ApiController] class C : Controller { public int Get() => 1; }",
        ]),

        ("csharp/http-client-per-request",
        [
            """class HomeController { public object Get() { using var c = new System.Net.Http.HttpClient(); return c.GetStringAsync("https://a.example"); } }""",
        ]),

        ("csharp/action-without-verb",
        [
            """[ApiController] class C { [Route("a")] public int Get() => 1; }""",
        ]),

        ("csharp/model-state-not-checked",
        [
            "class M { [System.ComponentModel.DataAnnotations.Required] public string? A { get; set; } } class HomeController { [HttpPost] public int Save(M m) => 1; }",
        ]),

        ("csharp/lowercase-long-suffix",
        [
            "class C { long a = 10l; }",
        ]),

        ("csharp/goto",
        [
            "class C { void M() { again: M(); goto again; } }",
        ]),

        ("csharp/parameter-renamed-in-override",
        [
            "class B { public virtual void M(int count) { } } class C : B { public override void M(int number) { } }",
        ]),

        ("csharp/unassigned-field",
        [
            "class C { private int limit; public int M(int a) => a + limit; }",
        ]),

        ("csharp/overwritten-assignment",
        [
            "class C { int M() { var a = N(1); a = N(2); return a; } int N(int a) => a; }",
        ]),

        ("csharp/unchecked-sum",
        [
            "using System.Linq; class C { int M(int[] a) => unchecked(a.Sum()); }",
        ]),

        ("csharp/varargs",
        [
            "class C { public void M(__arglist) { } }",
        ]),

        ("csharp/coverage-exclusion-without-reason",
        [
            "[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage] class C { }",
        ]),

        ("csharp/empty-block",
        [
            "class C { void M(bool a) { if (a) { } } }",
        ]),

        ("csharp/magic-number",
        [
            "class C { int M(int a) => a * 1; int N(int a) { return a * 37; } }",
        ]),

        ("csharp/suppressed-warning",
        [
            """class C { [SuppressMessage("a", "b")] void M() { } }""",
        ]),

        ("csharp/field-as-local",
        [
            "class C { int a; int M() { a = 3; return a + 1; } }",
        ]),

        ("csharp/abstract-class-as-interface",
        [
            "abstract class C { public abstract void M(); }",
        ]),

        ("csharp/number-without-separators",
        [
            "class C { const int A = 10000000; }",
        ]),

        ("csharp/keyword-as-name",
        [
            "class C { void M() { int async = 3; } }",
        ]),

        ("csharp/mergeable-try",
        [
            "class C { void M() { try { A(); } catch (E) { throw new F(); } try { B(); } catch (E) { throw new F(); } } }",
        ]),

        ("csharp/array-covariance",
        [
            "class A { } class B : A { } class C { A[] a = new B[1]; }",
        ]),

        ("csharp/redundant-modifier",
        [
            """sealed class C { public sealed override string ToString() => "a"; }""",
        ]),

        ("csharp/public-constant",
        [
            "public class C { public const int A = 3; }",
        ]),

        ("csharp/multidimensional-array",
        [
            "class C { int[,] a; }",
        ]),

        ("csharp/cast-to-implementation",
        [
            "interface I { } class A : I { } class C { void M(I i) { var a = (A)i; } }",
        ]),

        ("csharp/useless-suppress-finalize",
        [
            "sealed class C : IDisposable { public void Dispose() { GC.SuppressFinalize(this); } }",
        ]),

        ("csharp/roundabout-null-default",
        [
            """class C { string M(string a) => a != null ? a : "b"; }""",
            """class C { void M(string a) { if (a == null) { a = "b"; } } }""",
        ]),

        ("csharp/loop-as-linq",
        [
            "class C { void M(int[] a) { foreach (var b in a) { if (b > 1) { N(b); } } } }",
        ]),

        ("csharp/overlapping-overloads",
        [
            "class C { void M(int a) { } void M(int a, int b = 3) { } }",
        ]),

        ("csharp/redundant-property-name",
        [
            "class C { object M(D d) => new { A = d.A }; }",
        ]),

        ("csharp/misused-parameter-attribute",
        [
            "class C { void M([Optional] ref int a) { } }",
        ]),

        ("csharp/format-without-arguments",
        [
            """class C { string a = string.Format("b"); }""",
            """class C { string a = $"b"; }""",
        ]),

        ("csharp/overwritten-initializer",
        [
            "class C { int a = 3; C(int b) { a = b; } int M() => a; }",
        ]),

        ("csharp/parameter-named-like-method",
        [
            "class C { void Name(string name) { } }",
        ]),

        ("csharp/out-parameter",
        [
            "class C { public void M(out int a) { a = 1; } }",
        ]),

        ("csharp/unusual-indexer",
        [
            "class A { } class C { public int this[A a] => 1; }",
        ]),

        ("csharp/struct-without-equatable",
        [
            "public struct S { public int A; }",
        ]),

        ("csharp/get-executing-assembly",
        [
            "class C { object a = Assembly.GetExecutingAssembly(); }",
        ]),

        ("csharp/event-handler-signature",
        [
            "delegate void ChangedHandler(object sender, ChangedEventArgs e);",
            "delegate int D(int a); class C { event D E; }",
        ]),

        ("csharp/outdated-base-type",
        [
            "class C : CollectionBase { }",
        ]),

        ("csharp/static-constructor",
        [
            "class C { static int a; static C() { a = 3; } }",
        ]),

        ("csharp/disposed-twice",
        [
            "class C { void M() { using (var a = N()) { a.Dispose(); } } }",
        ]),

        ("csharp/uri-as-string",
        [
            "class C { public string HomeUrl { get; set; } }",
        ]),

        ("csharp/exposed-pointer",
        [
            "class C { public IntPtr Handle; }",
        ]),

        ("csharp/handle-without-finalizer",
        [
            """class C : IDisposable { IntPtr a; [DllImport("b")] private static extern void Free(IntPtr a); public void Dispose() { Free(a); } }""",
        ]),

        ("csharp/hidden-base-method",
        [
            "class A { public void M(string a) { } } class B : A { public void M(object a) { } }",
            "class A { public void M() { } } class B : A { private new void M() { } }",
        ]),

        ("csharp/reserved-enum-member",
        [
            "enum E { A, Reserved }",
        ]),

        ("csharp/nested-generic-parameter",
        [
            "class C { public void M(ICollection<ICollection<int>> a) { } }",
        ]),

        ("csharp/uninferable-type-parameter",
        [
            "class C { public void M<T>(int a) { } }",
        ]),

        ("csharp/enum-storage",
        [
            "enum E : byte { A }",
        ]),

        ("csharp/field-differs-by-case",
        [
            "class A { protected int Count; } class B : A { int count; }",
        ]),

        ("csharp/exception-constructors",
        [
            "public class BadException : Exception { }",
        ]),

        ("csharp/lowercase-normalization",
        [
            """class C { bool M(string a) => a.ToLowerInvariant() == "b"; }""",
        ]),

        ("csharp/type-named-like-framework",
        [
            "public class Drawing { }",
        ]),

        ("csharp/get-method-as-property",
        [
            "class C { int a; public int GetA() => a; }",
        ]),

        ("csharp/property-and-get-method",
        [
            "class C { public int A { get; set; } public int GetA() => 1; }",
        ]),

        ("csharp/flags-on-plain-enum",
        [
            "[System.Flags] enum E { A = 1, B = 2, C = 8, D = 7 }",
        ]),

        ("csharp/public-native-method",
        [
            """public class C { [DllImport("a")] public static extern int F(int b); }""",
        ]),

        ("csharp/prefer-datetimeoffset",
        [
            "class C { object a = DateTime.Now; }",
        ]),

        ("csharp/time-zone-converter",
        [
            """class C { object a = TZConvert.GetTimeZoneInfo("b"); }""",
        ]),

        ("csharp/hardcoded-date-format",
        [
            """class C { string M(DateTime a) => a.ToString("dd/MM/yyyy"); }""",
        ]),

        ("csharp/formattable-string",
        [
            """class C { string M(double a) => FormattableString.Invariant($"{a}"); }""",
        ]),

        ("csharp/log-placeholder-naming",
        [
            """class C { void M(ILogger logger, int id) { logger.LogInformation("{userId}", id); } }""",
        ]),

        ("csharp/raw-request-data",
        [
            """class AController : Controller { public IActionResult Get() { var a = Request.Query["b"]; return Ok(a); } }""",
        ]),

        ("csharp/route-only-on-actions",
        [
            """class AController : Controller { [HttpGet("b")] public IActionResult Get() => Ok(); [HttpGet] public IActionResult Other() => Ok(); }""",
        ]),

        ("csharp/undocumented-response",
        [
            "[ApiController] class AController : ControllerBase { [HttpGet] public IActionResult Get() => Ok(1); }",
        ]),

        ("csharp/forgiven-default",
        [
            "class C { int M(List<string> a) => a.FirstOrDefault()!.Length; }",
        ]),

        ("csharp/several-collection-includes",
        [
            "class A { public List<int> B { get; set; } public List<int> D { get; set; } } static class X { public static IQueryable<A> Include(this IQueryable<A> q, Func<A, object> f) => q; } class C { object M(IQueryable<A> q) => q.Include(a => a.B).Include(a => a.D); }",
        ]),

        ("csharp/narrowing-migration",
        [
            """class C : Migration { protected override void Up(MigrationBuilder b) { b.AlterColumn<string>(name: "A", table: "B", maxLength: 50, oldClrType: typeof(string), oldMaxLength: 100); } }""",
        ]),

        ("csharp/ignored-include",
        [
            "class C { object M(D db) => db.Orders.Include(o => o.Lines).Where(o => o.Id > 1).Select(o => o.Id); }",
        ]),

        ("csharp/split-declaration",
        [
            "class C { int M() { int a; a = N(); return a; } int N() => 1; }",
        ]),

        ("csharp/local-function-not-static",
        [
            "class C { int M(int a) { int N(int b) { return b + 1; } return N(a); } }",
        ]),

        ("csharp/object-as-lock",
        [
            "class C { private readonly object gate = new(); void M() { lock (gate) { N(); } } }",
        ]),

        ("csharp/hash-of-mutable-field",
        [
            "class C { int a; public override int GetHashCode() => a; }",
        ]),

        ("csharp/generic-compared-with-null",
        [
            "class C<T> { bool M(T a) => a == null; }",
        ]),

        ("csharp/missing-stathread",
        [
            "using System.Windows.Forms; class P { static void Main() { Application.Run(new F()); } }",
        ]),
    ];

    private static readonly (string Rule, string[] Snippets)[] SonarQubeNearMisses =
    [
        ("csharp/dropped-object",
        [
            """class C { void M() { new Job(); } } class Job { public Job() { System.Console.WriteLine("run"); } }""",
            "class C { object M() => new System.Text.StringBuilder(); }",
            "class C { void M() { new System.Threading.Thread(() => { }).Start(); } }",
        ]),

        ("csharp/delegate-subtraction",
        [
            "class C { int M(int a, int b) => a - b; }",
            "using System; class C { event Action? E; void M(Action a) { E -= a; } }",
        ]),

        ("csharp/base-object-identity",
        [
            "class B { int b; public override int GetHashCode() => b; public override bool Equals(object? o) => o is B; } class C : B { int a; public override int GetHashCode() => a ^ base.GetHashCode(); public override bool Equals(object? o) => o is C c && c.a == a; }",
            "class C { public override int GetHashCode() => base.GetHashCode(); public override bool Equals(object? o) => ReferenceEquals(this, o); }",
        ]),

        ("csharp/static-field-order",
        [
            "class C { static int b = 2; static int a = b + 1; }",
            "class C { static int a = B + 1; const int B = 2; }",
            "class C { static System.Func<int> a = () => b; static int b = 2; }",
        ]),

        ("csharp/datetime-primary-key",
        [
            "using System; class E { [Key] public int Id { get; set; } public DateTime Created { get; set; } }",
        ]),

        ("csharp/uninstantiable-class",
        [
            "class C { private C() { } public static C Create() => new(); }",
            "class C { private C() { } public C(int x) { } }",
            "class O { class C { private C() { } int x; } }",
        ]),

        ("csharp/redundant-collection-copy",
        [
            "class C { void M(string s) { foreach (var c in s) { System.Console.WriteLine(c); } } }",
            "using System.Linq; class C { void M(System.Collections.Generic.List<int> l) { foreach (var c in l.ToArray()) { l.Remove(c); } } }",
        ]),

        ("csharp/optional-argument-not-passed-to-base",
        [
            "class B { public virtual void M(int a = 1) { } } class C : B { public override void M(int a = 1) { System.Console.WriteLine(a); base.M(a); } }",
            "class B { public virtual void M(int a) { } } class C : B { public override void M(int a) { base.M(a); } }",
        ]),

        ("csharp/pure-void-method",
        [
            "class C { [System.Diagnostics.Contracts.Pure] public int M() => 1; }",
            "class C { [System.Diagnostics.Contracts.Pure] public void M(out int a) { a = 1; } public void N() { } }",
        ]),

        ("csharp/mutable-public-field",
        [
            "class C { public static readonly int Max = 3; private static int count; public const int Min = 1; }",
            """using System.Collections.Generic; class C { public static readonly IReadOnlyList<string> Names = new[] { "a" }; }""",
        ]),

        ("csharp/command-from-path",
        [
            """using System.Diagnostics; class C { void M() { Process.Start("/usr/bin/git", "status"); } }""",
        ]),

        ("csharp/accessor-of-another-field",
        [
            "class C { int width, height; public int Width { get => width; set => width = value; } public int Height { get => height; set => height = value; } }",
            "class C { int width; public int Width { get => width; } public int Size { get => width; } }",
        ]),

        ("csharp/public-writable-directory",
        [
            """class C { string M() => "/var/lib/app/export.csv"; string N() => "a/tmp/b"; }""",
        ]),

        ("csharp/xml-signature-key",
        [
            "using System.Security.Cryptography.Xml; class C { bool M(System.Xml.XmlDocument d, System.Security.Cryptography.RSA key) { SignedXml s = new SignedXml(d); return s.CheckSignature(key); } }",
        ]),

        ("csharp/invalid-log-template",
        [
            """class C { void M(Microsoft.Extensions.Logging.ILogger logger, int id) { logger.LogInformation("Order {Id} saved {{raw}} {Total:N2} {@User}", id, 1, 2); } }""",
            """class C { void M(ILog log) { log.LogIt("{"); } } interface ILog { void LogIt(string s); }""",
        ]),

        ("csharp/duplicate-log-placeholder",
        [
            """class C { void M(Microsoft.Extensions.Logging.ILogger logger, int a, int b) { logger.LogInformation("From {From} to {To}", a, b); } }""",
        ]),

        ("csharp/log-template-not-constant",
        [
            """class C { void M(Microsoft.Extensions.Logging.ILogger logger, int id) { logger.LogInformation("Order {Id}", id); logger.LogInformation("a" + "b"); } }""",
        ]),

        ("csharp/log-placeholder-order",
        [
            """class C { void M(Microsoft.Extensions.Logging.ILogger logger, int id, string name) { logger.LogInformation("{Id} is {Name}", id, name); } }""",
            """class C { void M(Microsoft.Extensions.Logging.ILogger logger, int id, string name) { logger.LogInformation("{Id} is {Name}", id, id); } }""",
        ]),

        ("csharp/exception-not-logged",
        [
            """class C { void M(Microsoft.Extensions.Logging.ILogger logger) { try { N(); } catch (System.Exception ex) { logger.LogError(ex, "Failed"); } } void N() { } }""",
            """class C { void M(Microsoft.Extensions.Logging.ILogger logger) { logger.LogError("Failed"); } }""",
        ]),

        ("csharp/js-invokable-not-public",
        [
            "class C { [JSInvokable] public void Refresh() { } void Other() { } }",
        ]),

        ("csharp/unsupported-query-parameter-type",
        [
            "class P { [SupplyParameterFromQuery] public int? Page { get; set; } [SupplyParameterFromQuery] public string[]? Tags { get; set; } }",
        ]),

        ("csharp/backslash-in-route",
        [
            """[Microsoft.AspNetCore.Mvc.Route("api/orders")] class C { [HttpGet(@"{id:regex(^\d+$)}")] public int Get() => 1; }""",
        ]),

        ("csharp/permissive-csp",
        [
            """class C { const string Csp = "default-src 'self'; script-src 'self' 'nonce-abc'; style-src 'self' 'unsafe-inline'"; }""",
        ]),

        ("csharp/mismatched-lock-release",
        [
            "class C { System.Threading.ReaderWriterLockSlim l = new(); void M() { l.EnterReadLock(); try { } finally { l.ExitReadLock(); } } }",
            "class C { System.Threading.ReaderWriterLockSlim l = new(); void M() { l.ExitWriteLock(); } }",
        ]),

        ("csharp/several-key-attributes",
        [
            "[PrimaryKey(nameof(A), nameof(B))] class E { [Key] public int A { get; set; } [Key] public int B { get; set; } }",
            "class E { [Key] public int A { get; set; } public int B { get; set; } }",
        ]),

        ("csharp/default-value-evaluated-once",
        [
            """class C { void M(dynamic p) { p.HasDefaultValueSql("now()"); p.HasDefaultValue(3); } }""",
        ]),

        ("csharp/cancellation-token-not-passed",
        [
            "using System.Threading; using System.Threading.Tasks; class C { async Task M(CancellationToken ct) { await Task.Delay(10, ct); } async Task N() { await Task.Delay(1); } }",
        ]),

        ("csharp/parameter-overwritten",
        [
            "class C { int M(int a) { if (a > 1) { return 1; } a = 3; return a; } }",
            """class C { void M(out int a) { a = 3; } string N(string? s) { s = s ?? ""; return s; } }""",
        ]),

        ("csharp/hardcoded-ip",
        [
            """class C { string Host = "127.0.0.1"; string Doc = "192.0.2.10"; string Version = "4.10.2.5"; string Any = "0.0.0.0"; }""",
        ]),

        ("csharp/type-naming",
        [
            "class MyType { } interface IThing { }",
        ]),

        ("csharp/member-naming",
        [
            "class C { void DoIt() { } int MyValue { get; set; } [Fact] public void Does_it() { } }",
        ]),

        ("csharp/type-suffix",
        [
            "class BadThingException : System.Exception { } enum Color { Red } class C { }",
        ]),

        ("csharp/async-suffix",
        [
            "using System.Threading.Tasks; class C { Task LoadAsync() => Task.CompletedTask; void Save() { } }",
        ]),

        ("csharp/override-default-changed",
        [
            "class B { public virtual void M(int a = 1) { } } class C : B { public override void M(int a = 1) { } }",
            "class C { void M(int a = 2) { } }",
        ]),

        ("csharp/console-output",
        [
            """class Program { static void Main() { System.Console.WriteLine("x"); } }""",
            """class C { void M(System.IO.TextWriter w) { w.WriteLine("x"); } }""",
        ]),

        ("csharp/file-too-long",
        [
            "class C { }",
        ]),

        ("csharp/method-too-long",
        [
            "class C { void M() { } }",
        ]),

        ("csharp/complex-condition",
        [
            "class C { bool M(bool a, bool b, bool c, bool d) => a && b || c && d; }",
        ]),

        ("csharp/deep-nesting",
        [
            """class C { void M(bool a) { if (a) { while (a) { foreach (var x in "a") { a = false; } } } } }""",
        ]),

        ("csharp/deep-inheritance",
        [
            "class A { } class B : A { } class C : B { }",
        ]),

        ("csharp/too-many-type-parameters",
        [
            "class C<A, B> { }",
        ]),

        ("csharp/too-many-switch-cases",
        [
            "class C { void M(int a) { switch (a) { case 1: break; case 2: break; } } }",
        ]),

        ("csharp/long-switch-case",
        [
            "class C { void M(int a) { switch (a) { case 1: break; } } }",
        ]),

        ("csharp/duplicate-string-literal",
        [
            """class C { string[] M() => new[] { "hello", "hello", "a", "a", "a", "a" }; }""",
        ]),

        ("csharp/public-field",
        [
            "class C { public int Count { get; set; } public const int A = 1; public readonly int B = 2; int c; } struct S { public int X; }",
        ]),

        ("csharp/redundant-parentheses",
        [
            "class C { int M(int a) => (a + 1) * 2; }",
        ]),

        ("csharp/shadowed-field",
        [
            "class C { int count; int M() { var total = count; return total; } static int N() { var count = 1; return count; } }",
        ]),

        ("csharp/general-exception-thrown",
        [
            """class C { void M() { throw new System.InvalidOperationException("x"); } }""",
        ]),

        ("csharp/assignment-in-expression",
        [
            "class C { void M(int a, int b) { a = b = 0; while ((a = N()) > 0) { } } int N() => 0; }",
        ]),

        ("csharp/obsolete-without-explanation",
        [
            """class C { [System.Obsolete("Use N instead.")] void M() { } [Fact] void N() { } }""",
        ]),

        ("csharp/unused-private-member",
        [
            "class C { void Used() { } public void M() { Used(); } [Fact] void T() { } }",
            "partial class C { void MaybeUsed() { } }",
        ]),

        ("csharp/unread-private-field",
        [
            "class C { private int total; public int M() { total = 3; return total; } }",
            "class C { private int total; public void M() { total += 1; } }",
        ]),

        ("csharp/unused-local",
        [
            "class C { int M() { var a = 1; return a; } void N(System.IO.Stream s) { using var r = s; } }",
        ]),

        ("csharp/unused-parameter",
        [
            "class C { public int M() => N(1, 2); private int N(int a, int b) => a + b; public int P(int unused) => 1; }",
            "using System; class C { public event EventHandler? E; public void M() { E += OnE; } private void OnE(object? sender, EventArgs e) { M(); } }",
        ]),

        ("csharp/unused-type-parameter",
        [
            "class C<T> { T? a; int M<U>(U b) { return b is null ? 0 : 1; } } interface I<T> { }",
        ]),

        ("csharp/exit-call",
        [
            "class Program { static void Main() { System.Environment.Exit(1); } }",
        ]),

        ("csharp/count-instead-of-any",
        [
            "using System.Linq; using System.Collections.Generic; class C { bool M(IEnumerable<int> e, List<int> l) => e.Count() > 3 || l.Count > 0 || e.Any(); }",
        ]),

        ("csharp/throw-in-finally",
        [
            "class C { void M() { try { throw new System.InvalidOperationException(); } finally { M(); } } }",
        ]),

        ("csharp/null-collection-returned",
        [
            "using System.Collections.Generic; class C { List<int>? M() => null; string? N() => null; int[] P() => []; }",
        ]),

        ("csharp/useless-override",
        [
            "class D : B { public override void M(int a) { base.M(a + 1); } } class B { public virtual void M(int a) { } }",
        ]),

        ("csharp/nested-block",
        [
            "class C { void M(bool a) { if (a) { M(a); } } void N(int a) { switch (a) { case 1: { break; } } } }",
        ]),

        ("csharp/gc-collect",
        [
            "class C { void M(Garbage g) { g.Collect(); } } class Garbage { public void Collect() { } }",
        ]),

        ("csharp/commented-out-code",
        [
            "class C { void M() {\n// Loads the total (see the docs); then saves it.\n// e.g. a = 1\n} }",
        ]),

        ("csharp/for-as-while",
        [
            "class C { void M() { for (var i = 0; i < 3; i++) { } for (; ; ) { } } }",
        ]),

        ("csharp/loop-counter-changed",
        [
            "class C { void M() { for (var i = 0; i < 9; i++) { var j = i; j++; } for (var k = 0; k < 9;) { k++; } } }",
        ]),

        ("csharp/ignored-test",
        [
            """class C { [TestMethod, Ignore("Waits for the new server")] public void M() { } [TestMethod] public void N() { } }""",
        ]),

        ("csharp/string-concatenation-in-loop",
        [
            """class C { string M(string[] a) { var n = 0; foreach (var x in a) { var s = "a"; s += x; n += s.Length; } return n.ToString(); } }""",
        ]),

        ("csharp/null-reference-caught",
        [
            "class C { void M() { try { M(); } catch (System.ArgumentNullException) { throw; } } }",
        ]),

        ("csharp/reference-equality",
        [
            "class V { } class C { bool M(V a, V b, string s, string t) => a == b || s == t; }",
        ]),

        ("csharp/virtual-call-in-constructor",
        [
            "class C { public C() { Init(); } private void Init() { } } sealed class D { public D() { ToString(); } }",
        ]),

        ("csharp/redundant-tostring",
        [
            "class C { string M(int s) => s.ToString(); string N(System.Text.StringBuilder b) => b.ToString(); }",
        ]),

        ("csharp/duplicate-branch",
        [
            "class C { void M(int a) { if (a == 1) { N(1); N(2); } else if (a == 2) { N(1); } else { N(1); N(3); } } void N(int a) { } }",
        ]),

        ("csharp/redundant-cast",
        [
            "class C { int M(long a) => (int)a; object N(string s) => (object)s; }",
        ]),

        ("csharp/redundant-base-type",
        [
            "enum E : byte { A } class C : System.IDisposable { public void Dispose() { } }",
        ]),

        ("csharp/empty-class",
        [
            "class C { int a; } class D : System.Exception { } partial class E { }",
        ]),

        ("csharp/log-and-rethrow",
        [
            """class C { void M(ILogger logger) { try { } catch (System.Exception e) { logger.LogError(e, "x"); } try { } catch { throw; } } }""",
        ]),

        ("csharp/protected-in-sealed",
        [
            "sealed class C { private int a; protected override void Finalize2() { } } class D { protected int a; }",
        ]),

        ("csharp/misleading-exception-name",
        [
            "class PaymentException : System.Exception { } class DomainException : Lib.BaseException { }",
        ]),

        ("csharp/non-short-circuit",
        [
            "class C { bool M(string? s) => s != null && s.Length > 1; int N(int a) => a & 3; }",
        ]),

        ("csharp/modulus-equality",
        [
            "class C { bool M(int a, uint b) => a % 2 != 0 || a % 2 == 0 || b % 2 == 1; bool N(string s) => s.Length % 2 == 1; }",
        ]),

        ("csharp/pointless-comparison",
        [
            "class C { bool M(int a, uint b) => a >= 0 || b > 0; }",
        ]),

        ("csharp/roundabout-type-check",
        [
            "class C { bool M(object o, System.Type t) => o is string || t.IsAssignableFrom(o.GetType()); }",
        ]),

        ("csharp/catch-all",
        [
            "class C { void M() { try { M(); } catch (System.IO.IOException) { M(); } try { } catch { throw; } } }",
        ]),

        ("csharp/swapped-arguments",
        [
            "class C { void Resize(int width, int height) { } void M(int width, int height, int a) { Resize(width, height); Resize(height, a); Resize(width: height, height: width); } }",
        ]),

        ("csharp/virtual-event",
        [
            "class C { public event System.EventHandler? E; protected virtual void OnE() => E?.Invoke(this, System.EventArgs.Empty); }",
        ]),

        ("csharp/trivial-property",
        [
            "class C { int a; public int A { get => a; set => a = value + 1; } public int B { get; set; } }",
        ]),

        ("csharp/could-be-static",
        [
            "class C { int b; int M(int a) { return a + b; } static int N() => 1; public int P() => 2; }",
        ]),

        ("csharp/collection-copied-by-property",
        [
            "using System.Linq; class C { int[] a = []; public int[] GetA() => a.ToArray(); public int[] B => a; }",
        ]),

        ("csharp/throwing-getter",
        [
            """class C { public int A { get { throw new System.InvalidOperationException("x"); } } public int M() { throw new System.ArgumentException("x"); } }""",
        ]),

        ("csharp/write-only-property",
        [
            "class C { public int A { get; set; } public int B { get; } }",
        ]),

        ("csharp/useless-bit-operation",
        [
            "class C { int M(int a) => a | 1; }",
        ]),

        ("csharp/control-character-in-literal",
        [
            """class C { string M() => "a\tb"; char N() => ' '; }""",
        ]),

        ("csharp/misleading-indentation",
        [
            "class C { void M(bool a) {\n    if (a)\n        N(1);\n    N(2);\n    if (a) {\n        N(1);\n        N(2);\n    }\n} void N(int a) { } }",
        ]),

        ("csharp/index-of-positive",
        [
            "class C { bool M(string s) => s.IndexOf('a') >= 0 || s.IndexOf('a') != -1 || s.IndexOf('a') > 1; }",
        ]),

        ("csharp/static-written-by-instance",
        [
            "class C { static int count; int own; static void M() { count++; } void N() { own++; System.Threading.Interlocked.Increment(ref count); } void P() { lock (typeof(C)) { count++; } } }",
        ]),

        ("csharp/test-without-assertion",
        [
            "class C { [Fact] public void M() { Assert.True(N()); } [Fact] public void P() { N().Should().BeTrue(); } bool N() => true; }",
        ]),

        ("csharp/test-class-without-tests",
        [
            "[TestClass] class C { [TestMethod] public void M() { } } class D { public void M() { } }",
        ]),

        ("csharp/constant-assertion",
        [
            "class C { [Fact] public void M(bool a) { Assert.True(a); Assert.Equal(1, 2); } }",
        ]),

        ("csharp/repeated-condition",
        [
            "class C { void M(int a) { if (a == 1) { a = 2; } if (a == 1) { N(); } if (a == 2) { N(); } } void N() { } }",
        ]),

        ("csharp/sleep-in-test",
        [
            "class C { public void M() { System.Threading.Thread.Sleep(100); } }",
        ]),

        ("csharp/field-could-be-readonly",
        [
            "class C { private int a = 1; private readonly int b = 2; public void M() { a++; System.Console.WriteLine(b); } }",
            "class C { private int a; public C() { System.Action x = () => a = 1; } public void N(out int z) { z = a; } }",
        ]),

        ("csharp/dispose-without-interface",
        [
            "class C : System.IDisposable { public void Dispose() { } } ref struct S { public void Dispose() { } }",
        ]),

        ("csharp/incomplete-assertion",
        [
            "class C { [Fact] public void M(int a) { a.Should().Be(1); Check.That(a).IsEqualTo(1); } }",
        ]),

        ("csharp/roundabout-linq",
        [
            "using System.Linq; class C { bool M(int[] a) => a.Any(x => x > 1) || a.Where(x => x > 1).Select(x => x).Any() || a.Where((x, i) => i > 1).Any(); }",
        ]),

        ("csharp/reflection-of-private-members",
        [
            """using System.Reflection; class C { object? M(System.Type t) => t.GetField("a", BindingFlags.Public | BindingFlags.Instance); }""",
        ]),

        ("csharp/type-test-on-this",
        [
            "class C { bool M(C c) => c is D; } class D : C { }",
        ]),

        ("csharp/unused-stringbuilder",
        [
            """class C { string M() { var sb = new System.Text.StringBuilder(); sb.Append("a"); return sb.ToString(); } }""",
        ]),

        ("csharp/repeated-order-by",
        [
            "using System.Linq; class C { object M(string[] a) => a.OrderBy(x => x.Length).ThenBy(x => x); }",
        ]),

        ("csharp/missing-configure-await",
        [
            "using System.Threading.Tasks; class C { async Task M(Task t) { await t.ConfigureAwait(false); await Task.Yield(); } }",
        ]),

        ("csharp/foreach-hidden-cast",
        [
            "using System.Collections.Generic; class A { } class B : A { } class C { void M(List<B> l, System.Collections.ArrayList o) { foreach (A b in l) { b.ToString(); } foreach (string s in o) { s.ToString(); } } }",
        ]),

        ("csharp/shadowed-outer-member",
        [
            "class O { static int Max = 1; int own; class I { int own = 2; int Min = 1; } }",
        ]),

        ("csharp/caller-info-argument",
        [
            """using System.Runtime.CompilerServices; class C { void L(string m, [CallerMemberName] string c = "") { } void M(string c) { L("x"); L("x", c); } }""",
        ]),

        ("csharp/ignored-setter-value",
        [
            "class C { int a; public int A { get => a; set { a = value; } } public int B { get => a; set => throw new System.NotSupportedException(); } }",
        ]),

        ("csharp/unused-return-value",
        [
            "class C { public int M() { N(); return N(); } private int N() { return 1; } }",
        ]),

        ("csharp/duplicate-cast",
        [
            "class C { int M(object o) { if (o is string s) { return s.Length; } if (o is int) { return 1; } return 0; } }",
        ]),

        ("csharp/redundant-constructor",
        [
            "class C { int a; public C() { } public C(int a) { this.a = a; } } class D { private D() { } }",
        ]),

        ("csharp/default-argument",
        [
            "class C { void N(int a = 1) { } void M() { N(2); N(); } }",
        ]),

        ("csharp/empty-string-comparison",
        [
            """class C { bool M(string s) => string.IsNullOrEmpty(s) || s == "a"; }""",
        ]),

        ("csharp/private-class-not-sealed",
        [
            "class O { private sealed class I { } private class B { } private sealed class D : B { } }",
        ]),

        ("csharp/empty-namespace",
        [
            "namespace N { class C { } }",
        ]),

        ("csharp/params-changed-in-override",
        [
            "class B { public virtual void M(params int[] a) { } } class C : B { public override void M(params int[] a) { } }",
        ]),

        ("csharp/event-never-raised",
        [
            "class C { public event System.EventHandler? E; void M() { E?.Invoke(this, System.EventArgs.Empty); } } interface I { event System.EventHandler? E; } class D : I { public event System.EventHandler? E; }",
        ]),

        ("csharp/could-be-const",
        [
            "class C { const int Max = 3; static readonly int[] A = { 1 }; static readonly int B = N(); static int N() => 1; }",
        ]),

        ("csharp/this-escapes-constructor",
        [
            "class C { int a; public C(int a) { this.a = a; } void M(System.Collections.Generic.List<C> all) { all.Add(this); } }",
        ]),

        ("csharp/constant-method",
        [
            "class C { const int Max = 3; public virtual int M() => 3; static int N(int a) => 3; }",
        ]),

        ("csharp/swapped-assertion-arguments",
        [
            "class C { [Fact] public void M(int a) { Assert.Equal(3, a); Assert.Equal(a, a + 1); } }",
        ]),

        ("csharp/logger-of-another-class",
        [
            "class C { public C(ILogger<C> logger) { } } class D<T> { public D(ILogger<T> logger) { } }",
        ]),

        ("csharp/expected-exception-attribute",
        [
            "class C { [TestMethod] public void M() { } }",
        ]),

        ("csharp/invalid-test-signature",
        [
            "class C { [Fact] public void M() { } [Fact] public async System.Threading.Tasks.Task N() { await System.Threading.Tasks.Task.Yield(); } }",
        ]),

        ("csharp/check-before-same-assignment",
        [
            "class C { int A { get; set; } int a; void M(int b) { if (A != b) { A = b; } if (a != b) { a = b; M(1); } } }",
        ]),

        ("csharp/rethrow-loses-stack",
        [
            "class C { void M() { try { M(); } catch (System.Exception e) { System.Console.WriteLine(e); throw; } } }",
        ]),

        ("csharp/redundant-default-case",
        [
            "class C { void M(int a) { switch (a) { case 1: M(2); break; default: M(3); break; } } }",
        ]),

        ("csharp/not-implemented",
        [
            "class C { void M() => throw new System.NotSupportedException(); }",
        ]),

        ("csharp/hidden-exception-type",
        [
            "public class ShopException : System.Exception { }",
        ]),

        ("csharp/equality-operator-on-class",
        [
            "struct S { public static bool operator ==(S a, S b) => true; public static bool operator !=(S a, S b) => false; }",
        ]),

        ("csharp/unexpected-throw",
        [
            """class C { public override string ToString() { return ""; } public void M() { throw new System.InvalidOperationException(); } }""",
        ]),

        ("csharp/redundant-params-array",
        [
            "class C { void N(params int[] a) { } void P(int[] a) { } void M() { N(1, 2); P(new[] { 1 }); } }",
        ]),

        ("csharp/empty-finalizer",
        [
            "class C { ~C() { M(); } void M() { } }",
        ]),

        ("csharp/assembly-load-from",
        [
            "class C { object M(string p) => System.Reflection.Assembly.Load(p); }",
        ]),

        ("csharp/equals-without-iequatable",
        [
            "class C : System.IEquatable<C> { public bool Equals(C? other) => true; public override bool Equals(object? o) => true; public override int GetHashCode() => 1; }",
        ]),

        ("csharp/wrong-argument-name",
        [
            """class C { void M(string name) { throw new System.ArgumentNullException("name"); } void N(string a) { throw new System.ArgumentException("bad", nameof(a)); } }""",
        ]),

        ("csharp/irregular-digit-groups",
        [
            "class C { int a = 1_000_000; int b = 0xFF_FF; double c = 1_000.25; int d = 10; }",
        ]),

        ("csharp/exposed-list",
        [
            "using System.Collections.Generic; public class C { public IReadOnlyList<int> A { get; } = new List<int>(); List<int> b = new(); }",
        ]),

        ("csharp/joined-conditionals",
        [
            "class C { void M(int a) {\nif (a == 1) {\na = 2;\n} else if (a == 2) {\na = 3;\n}\nif (a == 3) {\na = 4;\n}\n} }",
        ]),

        ("csharp/attribute-without-usage",
        [
            "[System.AttributeUsage(System.AttributeTargets.Class)] class MyAttribute : System.Attribute { }",
        ]),

        ("csharp/missing-braces",
        [
            "class C { void M(bool a) { if (a) { M(false); } else if (!a) { M(true); } } }",
        ]),

        ("csharp/else-if-without-else",
        [
            "class C { void M(int a) { if (a == 1) { a = 2; } else if (a == 2) { a = 3; } else { a = 4; } if (a == 5) { a = 1; } } }",
        ]),

        ("csharp/switch-without-default",
        [
            "class C { void M(int a) { switch (a) { case 1: M(2); break; default: M(3); break; } } }",
        ]),

        ("csharp/small-switch",
        [
            "class C { void M(int a) { switch (a) { case 1: M(2); break; case 2: M(4); break; default: M(3); break; } } }",
        ]),

        ("csharp/nested-switch",
        [
            "class C { void M(int a, int b) { switch (a) { case 1: break; } switch (b) { case 2: break; } } }",
        ]),

        ("csharp/several-declarations",
        [
            "class C { int a; int b; void M() { for (int i = 0, j = 1; i < j; i++) { } } }",
        ]),

        ("csharp/increment-in-expression",
        [
            "class C { void M(int a) { a++; for (var i = 0; i < a; i++) { } } }",
        ]),

        ("csharp/hardcoded-uri",
        [
            """class C { string name = "https://api.shop.example/v1"; string url = "/orders"; string devUrl = "http://localhost:5080"; }""",
        ]),

        ("csharp/comparable-without-operators",
        [
            "class C : System.IComparable<C> { public int CompareTo(C? o) => 0; public override bool Equals(object? o) => true; public override int GetHashCode() => 1; public static bool operator <(C a, C b) => true; public static bool operator >(C a, C b) => true; }",
        ]),

        ("csharp/flags-zero-name",
        [
            "[System.Flags] enum E { None = 0, A = 1 } enum F { Zero = 0 }",
        ]),

        ("csharp/static-in-generic-type",
        [
            "class C<T> { static T? last; const int Max = 1; } class D { static int count; }",
        ]),

        ("csharp/dispose-pattern",
        [
            "sealed class C : System.IDisposable { public void Dispose() { } } class D : System.IDisposable { public void Dispose() { Dispose(true); } protected virtual void Dispose(bool d) { } }",
        ]),

        ("csharp/empty-interface",
        [
            "interface I { void M(); } interface J : I, System.IDisposable { }",
        ]),

        ("csharp/unsealed-equatable",
        [
            "sealed class C : System.IEquatable<C> { public bool Equals(C? o) => true; }",
        ]),

        ("csharp/unsealed-attribute",
        [
            "sealed class MyAttribute : System.Attribute { } class C { }",
        ]),

        ("csharp/missing-string-comparison",
        [
            """class C { bool M(string s) => s.StartsWith("a", System.StringComparison.Ordinal) || s.StartsWith('a'); string N(string s) => s.ToUpperInvariant(); }""",
        ]),

        ("csharp/parse-without-culture",
        [
            "class C { System.DateTime M(string s) => System.DateTime.Parse(s, System.Globalization.CultureInfo.InvariantCulture); int N(string s) => int.Parse(s); }",
        ]),

        ("csharp/local-time-stored",
        [
            "class C { System.DateTime M() => System.DateTime.UtcNow; }",
        ]),

        ("csharp/datetime-without-kind",
        [
            "class C { System.DateTime M() => new System.DateTime(2024, 1, 2, 0, 0, 0, System.DateTimeKind.Utc); }",
        ]),

        ("csharp/overloads-apart",
        [
            "class C { void M() { } void M(int a) { } void N() { } }",
        ]),

        ("csharp/identical-methods",
        [
            "class C { int M(int a) { a = a * 2; return a; } int N(int a) { a = a * 3; return a; } int P(int a) { return a; } int Q(int a) { return a; } }",
        ]),

        ("csharp/null-check-with-is",
        [
            "class C { bool M(object? o, object? p) => o is string || p != null && o is int; }",
        ]),

        ("csharp/null-event-arguments",
        [
            "class C { event System.EventHandler? E; static event System.EventHandler? S; void M() { E?.Invoke(this, System.EventArgs.Empty); S?.Invoke(null, System.EventArgs.Empty); } }",
        ]),

        ("csharp/extension-on-object",
        [
            "static class C { public static int M(this string o) => 1; public static int N(object o) => 1; }",
        ]),

        ("csharp/late-iterator-check",
        [
            "using System.Collections.Generic; class C { public IEnumerable<int> M(string s) { System.ArgumentNullException.ThrowIfNull(s); return It(); IEnumerable<int> It() { yield return 1; } } }",
        ]),

        ("csharp/late-async-check",
        [
            "using System.Threading.Tasks; class C { public Task M(string s) { System.ArgumentNullException.ThrowIfNull(s); return Task.CompletedTask; } }",
        ]),

        ("csharp/default-case-in-the-middle",
        [
            "class C { void M(int a) { switch (a) { case 1: M(1); break; case 3: M(3); break; default: M(2); break; } } }",
        ]),

        ("csharp/debugger-display-member",
        [
            """[System.Diagnostics.DebuggerDisplay("{Name,nq} {Name.Length}")] class C { public string Name => ""; }""",
        ]),

        ("csharp/empty-guid-creation",
        [
            "class C { System.Guid M() => System.Guid.NewGuid(); System.Guid N(string s) => new System.Guid(s); }",
        ]),

        ("csharp/substring-before-search",
        [
            "class C { int M(string s) => s.IndexOf('a', 3); int N(string s) => s.Substring(3).Length; }",
        ]),

        ("csharp/empty-comment",
        [
            "class C {\n// The total\n//\n// in euros\nint a; }",
        ]),

        ("csharp/value-task-misuse",
        [
            "using System.Threading.Tasks; class C { async Task M() { await N(); await N(); } ValueTask<int> N() => new(1); }",
        ]),

        ("csharp/clock-for-timing",
        [
            "using System; class C { TimeSpan M(DateTime created) => DateTime.UtcNow - created; }",
        ]),

        ("csharp/unix-epoch",
        [
            "class C { System.DateTime M() => System.DateTime.UnixEpoch; System.DateTime N() => new(1970, 1, 2); }",
        ]),

        ("csharp/list-method",
        [
            "using System.Linq; using System.Collections.Generic; class C { bool M(List<int> l, IEnumerable<int> e) => l.Exists(x => x > 1) || e.Any(x => x > 1) || l.Any(); }",
        ]),

        ("csharp/filter-after-sort",
        [
            "using System.Linq; class C { object M(int[] a) => a.Where(x => x > 1).OrderBy(x => x); }",
        ]),

        ("csharp/linq-instead-of-index",
        [
            "using System.Linq; class C { int M(int[] a, System.Collections.Generic.IEnumerable<int> e) => a[0] + e.First() + a.First(x => x > 1); }",
        ]),

        ("csharp/sorted-set-min-max",
        [
            "using System.Linq; class C { int M(System.Collections.Generic.SortedSet<int> s, int[] a) => s.Min + a.Min(); }",
        ]),

        ("csharp/single-character-string",
        [
            """class C { bool M(string s) => s.StartsWith('a') || s.StartsWith("ab") || s.StartsWith("a", System.StringComparison.OrdinalIgnoreCase); }""",
        ]),

        ("csharp/captured-dictionary-key",
        [
            "using System.Collections.Concurrent; class C { int M(ConcurrentDictionary<string, int> d, string k) => d.GetOrAdd(k, x => x.Length); }",
        ]),

        ("csharp/linked-list-ends",
        [
            "using System.Linq; class C { int M(System.Collections.Generic.LinkedList<int> l, int[] a) => l.Last!.Value + a.Last(); }",
        ]),

        ("csharp/any-instead-of-contains",
        [
            "using System.Linq; class C { bool M(int[] a, string[] s, int v) => a.Contains(v) || s.Any(x => x.Length == v); }",
        ]),

        ("csharp/absolute-action-route",
        [
            """[Route("api/orders")] class OrdersController { [HttpGet("list")] public int List() => 1; } class HomeController { [HttpGet("/")] public int Index() => 1; }""",
        ]),

        ("csharp/api-controller-base",
        [
            "[ApiController] class C : ControllerBase { public int Get() => 1; } [ApiController] class D : Controller { public object Get() => View(); }",
        ]),

        ("csharp/http-client-per-request",
        [
            "class Shop { static readonly System.Net.Http.HttpClient Client = new(); } class HomeController { public object Get(System.Net.Http.IHttpClientFactory f) => f.CreateClient(); }",
        ]),

        ("csharp/action-without-verb",
        [
            """[ApiController] class C { [HttpGet, Route("a")] public int Get() => 1; [HttpPost("b")] public int Post() => 1; }""",
        ]),

        ("csharp/model-state-not-checked",
        [
            "class M { [System.ComponentModel.DataAnnotations.Required] public string? A { get; set; } } class HomeController { [HttpPost] public int Save(M m) => ModelState.IsValid ? 1 : 0; [HttpPost] public int Id(int a) => 1; }",
        ]),

        ("csharp/lowercase-long-suffix",
        [
            "class C { long a = 10L; double b = 1d; }",
        ]),

        ("csharp/goto",
        [
            "class C { void M(int a) { switch (a) { case 1: goto case 2; case 2: break; } } }",
        ]),

        ("csharp/parameter-renamed-in-override",
        [
            "class B { public virtual void M(int count) { } } class C : B { public override void M(int count) { } public override bool Equals(object? other) => true; public override int GetHashCode() => 1; }",
        ]),

        ("csharp/unassigned-field",
        [
            "class C { private int limit; public C(int a) { limit = a; } public int M(int a) => a + limit; }",
        ]),

        ("csharp/overwritten-assignment",
        [
            "class C { int M() { var a = 0; a = N(2); a = N(a); return a; } int N(int a) => a; }",
        ]),

        ("csharp/unchecked-sum",
        [
            "using System.Linq; class C { int M(int[] a) => a.Sum(); }",
        ]),

        ("csharp/varargs",
        [
            "class C { public void M(params int[] a) { } }",
        ]),

        ("csharp/coverage-exclusion-without-reason",
        [
            """[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Generated")] class C { } class D { [Fact] public void M() { } }""",
        ]),

        ("csharp/empty-block",
        [
            "class C { void M(bool a) { if (a) { /* nothing to do */ } } void N() { } }",
        ]),

        ("csharp/magic-number",
        [
            "class C { const int Limit = 37; int N(int a) { return a * Limit + 1; } }",
        ]),

        ("csharp/suppressed-warning",
        [
            """class C { [Obsolete("a")] void M() { } }""",
        ]),

        ("csharp/field-as-local",
        [
            "class C { int a; int b; int M() { a = 3; return a + 1; } int N() => a; int O() { b++; return b; } }",
        ]),

        ("csharp/abstract-class-as-interface",
        [
            "abstract class C { public abstract void M(); public void N() { } } interface I { void M(); }",
        ]),

        ("csharp/number-without-separators",
        [
            "class C { const int A = 10_000_000; const int B = 1000; }",
        ]),

        ("csharp/keyword-as-name",
        [
            "class C { async Task M() { await N(); } }",
        ]),

        ("csharp/mergeable-try",
        [
            "class C { void M() { try { A(); } catch (E) { throw new F(); } try { B(); } catch (G) { throw new F(); } } }",
        ]),

        ("csharp/array-covariance",
        [
            "class A { } class B : A { } class C { A[] a = new A[1]; B[] b = new B[1]; }",
        ]),

        ("csharp/redundant-modifier",
        [
            """class C { public sealed override string ToString() => "a"; }""",
        ]),

        ("csharp/public-constant",
        [
            "public class C { public static readonly int A = 3; const int B = 4; } class D { public const int A = 3; }",
        ]),

        ("csharp/multidimensional-array",
        [
            "class C { int[] a; int[][] b; }",
        ]),

        ("csharp/cast-to-implementation",
        [
            "interface I { } class A : I { } class C { void M(A i) { var a = (I)i; } }",
        ]),

        ("csharp/useless-suppress-finalize",
        [
            "class C : IDisposable { public void Dispose() { GC.SuppressFinalize(this); } ~C() { } }",
        ]),

        ("csharp/roundabout-null-default",
        [
            """class C { string M(string a) => a ?? "b"; string N(string a) => a != null ? a + "c" : "b"; }""",
        ]),

        ("csharp/loop-as-linq",
        [
            "class C { void M(int[] a) { foreach (var b in a) { if (b > 1) { N(b); } else { O(); } } } }",
        ]),

        ("csharp/overlapping-overloads",
        [
            "class C { void M(string a) { } void M(int a, int b = 3) { } }",
        ]),

        ("csharp/redundant-property-name",
        [
            "class C { object M(D d) => new { d.A, B = d.C }; }",
        ]),

        ("csharp/misused-parameter-attribute",
        [
            "class C { void M([Optional, DefaultParameterValue(3)] int a, ref int b) { } }",
        ]),

        ("csharp/format-without-arguments",
        [
            """class C { string M(int a) => string.Format("{0}", a) + $"{a}"; }""",
        ]),

        ("csharp/overwritten-initializer",
        [
            "class C { int a = 3; C(int b) { if (b > 0) { a = b; } } int c = 4; int M() => a + c; }",
        ]),

        ("csharp/parameter-named-like-method",
        [
            "class C { void Rename(string name) { } }",
        ]),

        ("csharp/out-parameter",
        [
            "class C { public bool TryM(out int a) { a = 1; return true; } public int N() => 1; }",
        ]),

        ("csharp/unusual-indexer",
        [
            "class C { public int this[int a] => 1; public int this[string a] => 2; }",
        ]),

        ("csharp/struct-without-equatable",
        [
            "public struct S : IEquatable<S> { public int A; public bool Equals(S o) => o.A == A; } public record struct R(int A);",
        ]),

        ("csharp/get-executing-assembly",
        [
            "class C { object a = typeof(C).Assembly; }",
        ]),

        ("csharp/event-handler-signature",
        [
            "class C { event EventHandler<ChangedEventArgs> E; } delegate void D(int a);",
        ]),

        ("csharp/outdated-base-type",
        [
            "class C : Collection<int> { } class D : Exception { }",
        ]),

        ("csharp/static-constructor",
        [
            "class C { static int a; static C() { a = 3; M(); } static void M() { } }",
        ]),

        ("csharp/disposed-twice",
        [
            "class C { void M() { using (var a = N()) { a.Flush(); } var b = N(); b.Dispose(); } }",
        ]),

        ("csharp/uri-as-string",
        [
            "class C { public Uri HomeUrl { get; set; } public string Name { get; set; } }",
        ]),

        ("csharp/exposed-pointer",
        [
            "class C { private IntPtr handle; public readonly IntPtr Other; }",
        ]),

        ("csharp/handle-without-finalizer",
        [
            """class C : IDisposable { IntPtr a; [DllImport("b")] private static extern void Free(IntPtr a); public void Dispose() { Free(a); } ~C() { Free(a); } }""",
        ]),

        ("csharp/hidden-base-method",
        [
            "class A { public virtual void M(string a) { } } class B : A { public override void M(string a) { } public void M(int a) { } }",
        ]),

        ("csharp/reserved-enum-member",
        [
            "enum E { A, Reservation }",
        ]),

        ("csharp/nested-generic-parameter",
        [
            "class C { public void M(ICollection<int> a) { } }",
        ]),

        ("csharp/uninferable-type-parameter",
        [
            "class C { public void M<T>(T a) { } }",
        ]),

        ("csharp/enum-storage",
        [
            "enum E { A } enum F : int { A }",
        ]),

        ("csharp/field-differs-by-case",
        [
            "class A { protected int Count; } class B : A { int size; }",
        ]),

        ("csharp/exception-constructors",
        [
            "public class BadException : Exception { public BadException(string message) : base(message) { } public BadException(string message, Exception inner) : base(message, inner) { } }",
        ]),

        ("csharp/lowercase-normalization",
        [
            """class C { bool M(string a) => a.Equals("b", StringComparison.OrdinalIgnoreCase); }""",
        ]),

        ("csharp/type-named-like-framework",
        [
            "public class DrawingBoard { } class Text { }",
        ]),

        ("csharp/get-method-as-property",
        [
            "class C { int a; public int A => a; public int GetB() => N(); int N() => a; }",
        ]),

        ("csharp/property-and-get-method",
        [
            "class C { public int A { get; set; } public int GetB() => 1; }",
        ]),

        ("csharp/flags-on-plain-enum",
        [
            "[System.Flags] enum E { A = 1, B = 2, C = 3, D = 4 }",
        ]),

        ("csharp/public-native-method",
        [
            """public class C { [DllImport("a")] private static extern int F(int b); } static class N { [DllImport("a")] public static extern int F(int b); }""",
        ]),

        ("csharp/prefer-datetimeoffset",
        [
            "class C { object a = DateTimeOffset.Now; }",
        ]),

        ("csharp/time-zone-converter",
        [
            """class C { object a = TimeZoneInfo.FindSystemTimeZoneById("b"); }""",
        ]),

        ("csharp/hardcoded-date-format",
        [
            """class C { string M(DateTime a) => a.ToString("d") + a.ToString("yyyy-MM-dd"); }""",
        ]),

        ("csharp/formattable-string",
        [
            """class C { string M(double a) => string.Create(CultureInfo.InvariantCulture, $"{a}"); }""",
        ]),

        ("csharp/log-placeholder-naming",
        [
            """class C { void M(ILogger logger, int id) { logger.LogInformation("{UserId}", id); } }""",
        ]),

        ("csharp/raw-request-data",
        [
            "class AController : Controller { public IActionResult Get([FromQuery] string b) => Ok(b); }",
        ]),

        ("csharp/route-only-on-actions",
        [
            """[Route("a")] class AController : Controller { [HttpGet("b")] public IActionResult Get() => Ok(); [HttpGet] public IActionResult Other() => Ok(); }""",
        ]),

        ("csharp/undocumented-response",
        [
            "[ApiController] class AController : ControllerBase { [HttpGet] public ActionResult<int> Get() => Ok(1); }",
        ]),

        ("csharp/forgiven-default",
        [
            "class C { int M(List<string> a) => a.First().Length; }",
        ]),

        ("csharp/several-collection-includes",
        [
            "class A { public List<int> B { get; set; } public string D { get; set; } } static class X { public static IQueryable<A> Include(this IQueryable<A> q, Func<A, object> f) => q; } class C { object M(IQueryable<A> q) => q.Include(a => a.B).Include(a => a.D); }",
        ]),

        ("csharp/narrowing-migration",
        [
            """class C : Migration { protected override void Up(MigrationBuilder b) { b.AlterColumn<long>(name: "A", table: "B", oldClrType: typeof(int)); } }""",
        ]),

        ("csharp/ignored-include",
        [
            "class C { object M(D db) => db.Orders.Include(o => o.Lines).Where(o => o.Id > 1).ToList(); object N(D db) => db.Orders.Include(o => o.Lines).Select(o => F(o)); }",
        ]),

        ("csharp/split-declaration",
        [
            "class C { int M(bool b) { int a; if (b) { a = 1; } else { a = 2; } return a; } }",
        ]),

        ("csharp/local-function-not-static",
        [
            "class C { int M(int a) { int N(int b) { return b + a; } static int O(int b) => b; return N(1) + O(1); } }",
        ]),

        ("csharp/object-as-lock",
        [
            "class C { private readonly Lock gate = new(); void M() { lock (gate) { N(); } } }",
        ]),

        ("csharp/hash-of-mutable-field",
        [
            "class C { readonly int a; public override int GetHashCode() => a; }",
        ]),

        ("csharp/generic-compared-with-null",
        [
            "class C<T> where T : class { bool M(T a) => a == null; }",
        ]),

        ("csharp/missing-stathread",
        [
            "using System.Windows.Forms; class P { [STAThread] static void Main() { Application.Run(new F()); } }",
        ]),
    ];
}
