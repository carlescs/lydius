namespace Lydius.Rules.Go.Tests;

/// <summary>Cases for the rules about bugs, code smells and style.</summary>
public sealed partial class RuleTests
{
    private static readonly (string Rule, string[] Reported, string[] Ignored)[] QualityCases =
    [
        ("go/fatal-in-goroutine",
        [
            "func TestA(t *testing.T) { go func() { t.Fatal(\"x\") }() }",
            "func TestA(t *testing.T) { go func() { if err != nil { t.FailNow() } }() }",
        ],
        [
            "func TestA(t *testing.T) { t.Fatal(\"x\") }",
            "func TestA(t *testing.T) { go func() { t.Error(\"x\") }() }",
            "func TestA(t *testing.T) { t.Run(\"a\", func(t *testing.T) { t.Fatal(\"x\") }) }",
        ]),

        ("go/transaction-without-rollback",
        [
            "func f(db *sql.DB) error { tx, err := db.Begin(); if err != nil { return err }; if _, err := tx.Exec(\"x\"); err != nil { return err }; return tx.Commit() }",
        ],
        [
            "func f(db *sql.DB) error { tx, err := db.Begin(); if err != nil { return err }; defer tx.Rollback(); return tx.Commit() }",
            "func f(db *sql.DB) (*sql.Tx, error) { tx, err := db.Begin(); return tx, err }",
            "func f(db *sql.DB) { tx, _ := db.Begin(); defer finish(tx); tx.Commit() }",
        ]),

        ("go/cancel-not-deferred",
        [
            "func f(ctx context.Context) { ctx, _ = context.WithTimeout(ctx, time.Second); g(ctx) }",
            "func f(ctx context.Context) error { ctx, cancel := context.WithCancel(ctx); if err := g(ctx); err != nil { return err }; cancel(); return nil }",
        ],
        [
            "func f(ctx context.Context) { ctx, cancel := context.WithCancel(ctx); defer cancel(); g(ctx) }",
            "func f(ctx context.Context) (context.Context, context.CancelFunc) { ctx, cancel := context.WithCancel(ctx); return ctx, cancel }",
            "func f(ctx context.Context) { ctx, cancel := context.WithCancel(ctx); go func() { <-done; cancel() }(); g(ctx) }",
            "func f(ctx context.Context) { for { c, cancel := context.WithCancel(ctx); g(c); cancel() } }",
        ]),

        ("go/context-ignored",
        [
            "func f(ctx context.Context) { g(context.Background()) }",
            "func f(ctx context.Context) { c, cancel := context.WithTimeout(context.TODO(), t); defer cancel(); g(c) }",
        ],
        [
            "func f() { g(context.Background()) }",
            "func f(ctx context.Context) { if ctx == nil { ctx = context.Background() }; g(ctx) }",
            "func f(ctx context.Context) { go func() { g(context.Background()) }() }",
            "func f(_ context.Context) { g(context.Background()) }",
        ]),

        ("go/context-in-struct",
        [
            "type S struct { ctx context.Context }",
        ],
        [
            "type S struct { cancel context.CancelFunc }",
            "type F func(ctx context.Context)",
        ]),

        ("go/busy-wait",
        [
            "{ for !done { } }",
            "{ for { select { default: } } }",
            "{ for !ready.Load() { runtime.Gosched() } }",
            "{ for atomic.LoadInt32(&n) == 0 { time.Sleep(time.Millisecond) } }",
        ],
        [
            "{ for { select { case <-c: return; default: work() } } }",
            "{ for sc.Scan() { } }",
            "{ for i := 0; i < 3; i++ { } }",
            "{ for range ch { } }",
            "{ for !done { work() } }",
        ]),

        ("go/response-body-not-closed",
        [
            "func f() { resp, err := http.Get(u); if err != nil { return }; b, _ := io.ReadAll(resp.Body); use(b) }",
            "func f(c *http.Client, r *http.Request) { _, err := c.Do(r); use(err) }",
        ],
        [
            "func f() { resp, err := http.Get(u); if err != nil { return }; defer resp.Body.Close() }",
            "func f() (*http.Response, error) { resp, err := http.Get(u); return resp, err }",
            "func f(c *store) { v, err := c.Get(k); use(err) }",
            "func f() { resp, _ := http.Get(u); drain(resp.Body) }",
        ]),

        ("go/interface-data",
        [
            "{ reflect.ValueOf(x).InterfaceData() }",
        ],
        [
            "{ reflect.ValueOf(x).Interface() }",
        ]),

        ("go/bytes-compare-equality",
        [
            "{ if bytes.Compare(a, b) == 0 { f() } }",
            "{ x := bytes.Compare(a, b) != 0; use(x) }",
        ],
        [
            "{ if bytes.Compare(a, b) < 0 { f() } }",
            "{ if bytes.Equal(a, b) { f() } }",
        ]),

        ("go/blank-import-without-comment",
        [
            "package a\n\nimport (\n\t\"fmt\"\n\n\t_ \"github.com/lib/pq\"\n)",
        ],
        [
            "package a\n\nimport (\n\t_ \"github.com/lib/pq\" // registers the driver\n)",
            "package a\n\nimport (\n\t// Drivers.\n\t_ \"github.com/lib/pq\"\n\t_ \"github.com/x/y\"\n)",
            "package main\n\nimport _ \"github.com/lib/pq\"",
            "package a\n\nimport _ \"embed\"",
            "package a\n\nimport _ \"unsafe\"",
        ]),

        ("go/narrow-if-variable",
        [
            "{ if n := size(); n > 3 { grow() } }",
        ],
        [
            "{ if n := size(); n > 3 { grow(n) } }",
            "{ if _, ok := m[k]; ok { grow() } }",
            "{ if size() > 3 { grow() } }",
        ]),

        ("go/interface-naming",
        [
            "type Store interface { Save() error }",
        ],
        [
            "type Saver interface { Save() error }",
            "type Store interface { Save() error; Load() error }",
        ]),

        ("go/anonymous-struct",
        [
            "type S struct { A struct { B int; C int } }",
        ],
        [
            "type S struct { A B }",
            "var cases = []struct { a, b int; c string }{{1, 2, \"\"}}",
        ]),

        ("go/ungrouped-parameters",
        [
            "func f(a int, b int) {}",
        ],
        [
            "func f(a, b int) {}",
            "func f(a int, b string) {}",
            "func f(int, int) {}",
        ]),

        ("go/separate-imports",
        [
            "package a\n\nimport \"fmt\"\nimport \"os\"",
        ],
        [
            "package a\n\nimport (\n\t\"fmt\"\n\t\"os\"\n)",
            "package a\n\nimport \"C\"\nimport \"os\"",
        ]),

        ("go/duplicate-import",
        [
            "package a\n\nimport (\n\t\"fmt\"\n\tf \"fmt\"\n)",
            "package a\n\nimport fmt \"fmt\"",
        ],
        [
            "package a\n\nimport (\n\t\"math/rand\"\n\tcrand \"crypto/rand\"\n)",
            "package a\n\nimport (\n\t\"image/png\"\n\t_ \"image/png\"\n)",
        ]),

        ("go/unnecessary-semicolon",
        [
            "func f() {\n\ta();\n\tb()\n}",
        ],
        [
            "func f() {\n\ta(); b()\n}",
            "func f() {\n\ta()\n\tb()\n}",
        ]),

        ("go/several-statements-per-line",
        [
            "func f() {\n\ta(); b()\n}",
        ],
        [
            "func f() {\n\ta()\n\tb()\n}",
            "func f() {\n\tif x := a(); x { b() }\n}",
        ]),

        ("go/function-naming",
        [
            "func save_order() { a() }",
        ],
        [
            "func saveOrder() { a() }",
            "func TestSave_empty(t *testing.T) { a() }",
        ]),

        ("go/variable-naming",
        [
            "{ order_id := 1; use(order_id) }",
            "func f(order_id int) { a() }",
        ],
        [
            "{ orderID := 1; use(orderID) }",
            "{ _, err := a(); use(err) }",
        ]),

        ("go/line-too-long",
        [
            "var a = \"" + new string('x', 130) + "\"",
        ],
        [
            "var a = \"x\"",
        ]),

        ("go/file-too-long",
        [
            "package a\n" + new string('\n', 1001) + "var a = 1",
        ],
        [
            "package a\nvar a = 1",
        ]),

        ("go/too-many-parameters",
        [
            "func f(a, b, c, d int, e, g, h, i string) {}",
        ],
        [
            "func f(a, b, c, d int, e, g, h string) {}",
        ]),

        ("go/function-too-long",
        [
            "func f() {\n" + string.Concat(Enumerable.Repeat("\ta()\n", 110)) + "}",
        ],
        [
            "func f() {\n\ta()\n}",
        ]),

        ("go/empty-block",
        [
            "{ if a { } }",
            "{ if a { b() } else { } }",
        ],
        [
            "{ if a { b() } }",
            "{ if a {\n// Nothing to do.\n} }",
            "{ for range ch { } }",
        ]),

        ("go/empty-function",
        [
            "func f() {}",
        ],
        [
            "func f() { a() }",
            "func f() {\n\t// Nothing yet.\n}",
            "func (nop) Close() {}",
            "//go:build windows\n\npackage a\n\nfunc f() {}",
        ]),

        ("go/else-if-without-else",
        [
            "{ if a { f() } else if b { g() } }",
        ],
        [
            "{ if a { f() } else if b { g() } else { h() } }",
            "{ if a { f() } }",
        ]),

        ("go/switch-without-default",
        [
            "{ switch a { case 1: f() } }",
        ],
        [
            "{ switch a { case 1: f(); default: g() } }",
            "{ select { case <-c: f() } }",
        ]),

        ("go/deep-nesting",
        [
            "{ if a { for b { if c { switch d { case 1: if e { f() } } } } } }",
        ],
        [
            "{ if a { for b { if c { switch d { case 1: f() } } } } }",
        ]),

        ("go/shadowed-builtin",
        [
            "{ len := 3; use(len) }",
            "func f(string int) { a() }",
            "type error struct{}",
        ],
        [
            "{ length := 3; use(length) }",
            "type s struct { len int }",
            "{ max := 3; use(max) }",
        ]),

        ("go/complex-condition",
        [
            "{ if a && b || c && d || e { f() } }",
        ],
        [
            "{ if a && b || c { f() } }",
        ]),

        ("go/redundant-parentheses",
        [
            "{ x := ((a + b)); use(x) }",
            "{ if (a) { f() } }",
            "func f() int { return (a) }",
        ],
        [
            "{ x := (a + b) * c; use(x) }",
            "{ if (a || b) && c { f() } }",
            "{ if (T{1}) == x { f() } }",
        ]),

        ("go/empty-statement",
        [
            "func f() {\n\ta();;\n}",
        ],
        [
            "func f() {\n\ta()\n}",
        ]),

        ("go/redundant-boolean-literal",
        [
            "func g(a bool) { if a == true { f() } }",
            "{ x := !false; use(x) }",
        ],
        [
            "{ if a { f() } }",
            "{ x := true; use(x) }",
            "{ if data[\"admin\"] == true { f() } }",
            "func f(v any) bool { return v == true }",
        ]),

        ("go/todo-comment",
        [
            "// TODO: later\npackage a",
            "package a\n\n// FIXME now\nvar a = 1",
        ],
        [
            "// Todos of a user\npackage a",
        ]),

        ("go/constant-condition",
        [
            "{ if true { f() } }",
            "{ if false { f() } }",
        ],
        [
            "{ if a { f() } }",
            "{ for true { f() } }",
        ]),

        ("go/long-switch-case",
        [
            "func f() {\n\tswitch a {\n\tcase 1:\n" + string.Concat(Enumerable.Repeat("\t\tb()\n", 20)) + "\t}\n}",
        ],
        [
            "{ switch a { case 1: b() } }",
        ]),

        ("go/duplicate-string-literal",
        [
            "var a = []string{\"repeated\", \"repeated\", \"repeated\", \"repeated\"}",
        ],
        [
            "var a = []string{\"repeated\", \"repeated\", \"repeated\"}",
            "var a = []string{\"a\", \"a\", \"a\", \"a\"}",
        ]),

        ("go/octal-literal",
        [
            "var a = 010",
            "var a = []int{012}",
        ],
        [
            "{ os.Chmod(p, 0644) }",
            "var a = 0o10",
            "var a = 0",
            "{ x := mode &^ 022; use(x) }",
            "var a = []int{01, 07, 001}",
        ]),

        ("go/missing-license-header",
        [
            "package a",
        ],
        [
            "// Copyright 2026 Acme.\npackage a",
            "// SPDX-License-Identifier: MIT\n\npackage a",
        ]),

        ("go/too-many-switch-cases",
        [
            "{ switch a { " + string.Join("; ", Enumerable.Range(0, 31).Select(i => $"case {i}: f()")) + " } }",
        ],
        [
            "{ switch a { case 1: f(); case 2: g() } }",
        ]),

        ("go/self-assignment",
        [
            "{ a = a }",
            "{ s.a = s.a }",
        ],
        [
            "{ a, b = b, a }",
            "{ s.a = a }",
            "{ a += a }",
        ]),

        ("go/unreachable-code",
        [
            "func f() int {\n\treturn 1\n\ta()\n}",
            "{ for { break; a() } }",
            "{ panic(\"x\"); a() }",
        ],
        [
            "func f() int { if a { return 1 }; return 2 }",
            "func f() int { panic(\"x\"); return 1 }",
            "{ goto end; a(); end: b() }",
        ]),

        ("go/identical-operands",
        [
            "{ if a.b > a.b { f() } }",
            "{ x := a && a; use(x) }",
            "func f(s string) bool { return s == s }",
        ],
        [
            "func f(x float64) bool { return x != x }",
            "{ x := a * a; use(x) }",
            "{ if next() == next() { f() } }",
            "{ x := 1 << 1; use(x) }",
            "func f(x float64) bool { return x-x == 0 }",
        ]),

        ("go/nested-switch",
        [
            "{ switch a { case 1: switch b { case 2: f() } } }",
        ],
        [
            "{ switch a { case 1: f() }; switch b { case 2: f() } }",
            "{ switch a { case 1: go func() { switch b { case 2: f() } }() } }",
        ]),

        ("go/repeated-condition",
        [
            "{ if a == 1 { f() } else if b { g() } else if a == 1 { h() } }",
            "{ switch { case a > 1: f(); case a > 1: g() } }",
        ],
        [
            "{ if a == 1 { f() } else if a == 2 { g() } }",
            "{ if err := f(); err != nil { a() } else if err := g(); err != nil { b() } }",
            "{ if next() { f() } else if next() { g() } }",
            "{ switch { case s == \"a b\": f(); case s == \"ab\": g() } }",
        ]),

        ("go/duplicate-branch",
        [
            "{ if a { f(); g() } else if b { f(); g() } }",
            "{ switch x { case 1: f(); g()\ncase 2: f(); g() } }",
        ],
        [
            "{ if a { f() } else if b { f() } }",
            "{ if a { f(); g() } else if b { g(); f() } }",
            "{ switch v := x.(type) { case int: f(v); g(v)\ncase string: f(v); g(v) } }",
        ]),

        ("go/same-branches",
        [
            "{ if a { f() } else { f() } }",
            "{ switch a { case 1: f(); default: f() } }",
        ],
        [
            "{ if a { f() } else { g() } }",
            "{ if a { f() } else if b { f() } }",
            "{ switch a { case 1: f(); case 2: f() } }",
        ]),

        ("go/inverted-boolean-check",
        [
            "{ if !(a == b) { f() } }",
        ],
        [
            "{ if a != b { f() } }",
            "{ if !(a < b) { f() } }",
            "{ if !(a && b) { f() } }",
        ]),

        ("go/reversed-operator",
        [
            "{ x =+ 1 }",
            "{ x =- y }",
            "{ x =! y }",
        ],
        [
            "{ x += 1 }",
            "{ x = -1 }",
            "{ x = !y }",
        ]),

        ("go/cognitive-complexity",
        [
            "{ if a { if b { if c { if d { if e { if f { g() } } } } } } }",
        ],
        [
            "{ if a { if b { g() } } }",
        ]),

        ("go/identical-functions",
        [
            "func a(x int) {\n\tf(x)\n\tg(x)\n}\n\nfunc b(x int) {\n\tf(x)\n\tg(x)\n}",
        ],
        [
            "func a(x int) {\n\tf(x)\n\tg(x)\n}\n\nfunc b(x int64) {\n\tf(x)\n\tg(x)\n}",
            "func (a A) m() {\n\tf()\n\tg()\n}\n\nfunc (a B) m() {\n\tf()\n\tg()\n}",
            "func a() {\n\tf()\n}\n\nfunc b() {\n\tf()\n}",
            "func (m *M) a() {\n\tr := m.Called()\n\tuse(r)\n}\n\nfunc (m *M) b() {\n\tr := m.Called()\n\tuse(r)\n}",
        ]),

        ("go/empty-comment",
        [
            "package a\n\n/* */\nvar a = 1",
        ],
        [
            "package a\n\n/* The answer. */\nvar a = 1",
            "package a\n\n/*****/\nvar a = 1",
        ]),
    ];
}
