namespace Lydius.Rules.TypeScript.Tests;

/// <summary>Cases for the rules that cover the SonarQube rules Lydius lacked (ADR 0079).</summary>
public sealed partial class RuleTests
{
    private static readonly (string Rule, string[] Snippets)[] SonarQubePositives =
    [
        ("typescript/jump-in-finally",
        [
            "function f() { try { g(); } finally { return 1; } }",
        ]),

        ("typescript/parameter-overwritten",
        [
            "function f(a: number) { a = 3; return a; }",
        ]),

        ("typescript/float-equality",
        [
            "const a = 0.1 + b === 0.3;",
        ]),

        ("typescript/with-statement",
        [
            "with (a) { b = 1; }",
        ]),

        ("typescript/bitwise-condition",
        [
            "if (a > 1 & b < 2) { c(); }",
        ]),

        ("typescript/duplicate-member",
        [
            "const o = { a: 1, b: 2, a: 3 };",
            "class C { f() { return 1; } f() { return 2; } }",
        ]),

        ("typescript/for-in-without-filter",
        [
            "for (const k in o) { f(o[k]); }",
        ]),

        ("typescript/self-assignment",
        [
            "this.a = this.a;",
        ]),

        ("typescript/single-iteration-loop",
        [
            "while (a) { f(); break; }",
        ]),

        ("typescript/unreachable-code",
        [
            "function f() { return 1; g(); }",
        ]),

        ("typescript/identical-operands",
        [
            "if (a.b === a.b) { c(); }",
            "const x = a.b && a.b;",
        ]),

        ("typescript/dropped-object",
        [
            "new Date();",
        ]),

        ("typescript/repeated-condition",
        [
            "if (a === 1) { f(); } else if (b) { g(); } else if (a === 1) { h(); }",
            "switch (a) { case 1: f(); break; case 1: g(); break; }",
        ]),

        ("typescript/useless-increment",
        [
            "function f(i: number) { return i++; }",
            "i = i++;",
        ]),

        ("typescript/reserved-name-bound",
        [
            "const NaN = 1;",
            "function f(arguments: string[]) { return 1; }",
        ]),

        ("typescript/infinite-loop",
        [
            "while (true) { f(); }",
            "for (;;) { f(); }",
        ]),

        ("typescript/ignored-result",
        [
            "name.trim();",
            "Math.max(a, b);",
        ]),

        ("typescript/wrong-loop-direction",
        [
            "for (let i = 0; i < 10; i--) { f(i); }",
        ]),

        ("typescript/null-dereference",
        [
            "if (a === null && a.length > 0) { f(); }",
            "if (a !== null || a.length > 0) { f(); }",
        ]),

        ("typescript/builtin-overwritten",
        [
            "Promise = require('bluebird');",
        ]),

        ("typescript/parseint-without-radix",
        [
            "const a = parseInt(b);",
        ]),

        ("typescript/setter-returns-value",
        [
            "class C { set a(v: number) { this.b = v; return v; } }",
        ]),

        ("typescript/nan-comparison",
        [
            "if (a === NaN) { f(); }",
        ]),

        ("typescript/reversed-operator",
        [
            "a =+ 1;",
            "a =- b;",
        ]),

        ("typescript/sort-without-compare",
        [
            "const a = [10, 9, 1].sort();",
            "function f(ids: number[]) { return ids.sort(); }",
        ]),

        ("typescript/new-on-function",
        [
            "const a = new Symbol('x');",
        ]),

        ("typescript/delete-on-variable",
        [
            "delete a;",
        ]),

        ("typescript/generator-without-yield",
        [
            "function* f() { g(); }",
        ]),

        ("typescript/several-values-in-case",
        [
            "switch (a) { case 1 || 2: f(); }",
            "switch (a) { case 1, 2: f(); }",
        ]),

        ("typescript/foreach-result-used",
        [
            "const a = b.forEach((x) => x + 1);",
        ]),

        ("typescript/in-on-primitive",
        [
            "if ('a' in 'abc') { f(); }",
        ]),

        ("typescript/template-in-plain-string",
        [
            "const name = 'a'; const b = 'Hello ${name}';",
        ]),

        ("typescript/callback-without-return",
        [
            "const a = b.map((x) => { x + 1; });",
        ]),

        ("typescript/empty-destructuring",
        [
            "const {} = a;",
            "function f({}) { return 1; }",
        ]),

        ("typescript/negated-left-operand",
        [
            "if (!a in b) { f(); }",
            "if (!a instanceof B) { f(); }",
        ]),

        ("typescript/missing-super-call",
        [
            "class A extends B { constructor() { this.a = 1; } }",
        ]),

        ("typescript/same-branches",
        [
            "const a = b ? 1 : 1;",
            "if (a) { f(); } else { f(); }",
            "switch (a) { case 1: f(); break; default: f(); }",
        ]),

        ("typescript/pointless-length-check",
        [
            "if (a.length >= 0) { f(); }",
        ]),

        ("typescript/error-not-thrown",
        [
            "if (!a) { new Error('no a'); }",
        ]),

        ("typescript/constructor-in-interface",
        [
            "interface A { constructor(): A; }",
        ]),

        ("typescript/invalid-typeof",
        [
            "if (typeof a === 'array') { f(); }",
        ]),

        ("typescript/element-overwritten",
        [
            "a[0] = 1; a[0] = 2;",
            "const m = new Map(); m.set('a', 1); m.set('a', 2);",
        ]),

        ("typescript/empty-collection-read",
        [
            "function f() { const a: string[] = []; for (const x of a) { g(x); } }",
        ]),

        ("typescript/accessor-of-another-field",
        [
            "class C { private _a = 1; private _b = 2; get a() { return this._a; } get b() { return this._a; } }",
        ]),

        ("typescript/pointless-intersection",
        [
            "type A = B & null;",
        ]),

        ("typescript/then-property",
        [
            "const a = { then() { return 1; } };",
        ]),

        ("typescript/recursive-accessor",
        [
            "class C { get a() { return this.a; } }",
            "class C { set a(v: number) { this.a = v; } }",
        ]),

        ("typescript/function-reference-in-iterator",
        [
            "const a = b.map(parseInt);",
        ]),

        ("typescript/get-with-body",
        [
            "fetch('/a', { body: JSON.stringify(b) });",
        ]),

        ("typescript/negated-equality-operand",
        [
            "if (!a === 'x') { f(); }",
        ]),

        ("typescript/reduce-without-start",
        [
            "const a = b.reduce((x, y) => x + y);",
        ]),

        ("typescript/optional-chain-then-use",
        [
            "const c = (a?.b).c;",
            "const { c } = a?.b;",
            "const c = [...a?.b];",
        ]),

        ("typescript/imprecise-number",
        [
            "const a = 9007199254740993;",
        ]),

        ("typescript/promise-executor-async",
        [
            "const p = new Promise(async (resolve) => { resolve(await f()); });",
            "a.forEach(async (x) => { await f(x); });",
        ]),

        ("typescript/constant-binary-result",
        [
            "if (a === []) { f(); }",
            "const a = b + 1 ?? 2;",
        ]),

        ("typescript/literal-called",
        [
            "const a = ['x' (b)];",
        ]),

        ("typescript/statement-without-effect",
        [
            "function f(a: number) { a === 3; g(); }",
            "function f(a: number) { a; g(); }",
        ]),

        ("typescript/extra-arguments",
        [
            "function f(a: number) { return a; } f(1, 2);",
        ]),

        ("typescript/unhandled-promise",
        [
            "async function f() { g(); } async function g() { await h(); }",
            "class C { async a() { this.b(); } async b() { await h(); } }",
        ]),

        ("typescript/world-accessible-file",
        [
            "fs.chmodSync(file, 0o777);",
            "fs.mkdir(dir, { mode: 0o777 }, cb);",
        ]),

        ("typescript/xxe",
        [
            "libxml.parseXml(body, { noent: true });",
        ]),

        ("typescript/message-origin",
        [
            "frame.contentWindow.postMessage(data, '*');",
            "window.addEventListener('message', (e) => { run(e.data); });",
        ]),

        ("typescript/command-from-path",
        [
            "import { spawn } from 'child_process'; spawn('git', ['log']);",
        ]),

        ("typescript/weak-tls-version",
        [
            "https.createServer({ minVersion: 'TLSv1.1' });",
        ]),

        ("typescript/short-key",
        [
            "crypto.generateKeyPairSync('rsa', { modulusLength: 1024 });",
            "crypto.createECDH('secp160r1');",
        ]),

        ("typescript/csrf-disabled",
        [
            "lusca({ csrf: false });",
            "csurf({ cookie: true, ignoreMethods: ['POST', 'GET'] });",
        ]),

        ("typescript/debug-in-production",
        [
            "import errorhandler from 'errorhandler'; app.use(errorhandler());",
        ]),

        ("typescript/permissive-cors",
        [
            "res.setHeader('Access-Control-Allow-Origin', '*');",
            "import cors from 'cors'; app.use(cors());",
            "app.use(cors({ origin: '*' }));",
        ]),

        ("typescript/window-open-opener",
        [
            "window.open('https://a.example', '_blank');",
        ]),

        ("typescript/template-escaping-disabled",
        [
            "nunjucks.configure('views', { autoescape: false });",
            "Handlebars.compile(t, { noEscape: true });",
        ]),

        ("typescript/cleartext-url",
        [
            "fetch('http://api.shop.net/orders');",
            "const baseUrl = 'http://api.shop.net/v1';",
        ]),

        ("typescript/public-writable-directory",
        [
            "fs.writeFileSync('/tmp/report.json', data);",
        ]),

        ("typescript/version-disclosed",
        [
            "import express from 'express'; const app = express();",
        ]),

        ("typescript/large-request-accepted",
        [
            "import multer from 'multer'; const upload = multer({ dest: 'up/' });",
            "app.use(express.json({ limit: '500mb' }));",
        ]),

        ("typescript/security-header-disabled",
        [
            "app.use(helmet({ contentSecurityPolicy: false }));",
            "app.use(helmet({ hsts: { maxAge: 100 } }));",
        ]),

        ("typescript/script-without-integrity",
        [
            "const s = document.createElement('script'); s.src = 'https://cdn.a.net/x.js'; document.head.append(s);",
        ]),

        ("typescript/session-fixation",
        [
            "app.post('/login', passport.authenticate('local'), (req, res) => { res.redirect('/'); });",
        ]),

        ("typescript/template-from-input",
        [
            "import pug from 'pug'; function f(name: string) { return pug.render('h1 ' + name); }",
        ]),

        ("typescript/static-files-with-session",
        [
            "import session from 'express-session'; app.use(session({ secret: s })); app.use(express.static('public'));",
        ]),

        ("typescript/sanitizer-bypass",
        [
            "DOMPurify.sanitize(html, { ADD_TAGS: ['script'] });",
        ]),

        ("typescript/hardcoded-ip",
        [
            "const host = '10.1.2.3';",
        ]),

        ("typescript/console-output",
        [
            "console.log('a');",
        ]),

        ("typescript/function-naming",
        [
            "function get_total() { return 1; }",
        ]),

        ("typescript/type-naming",
        [
            "class my_class { a = 1; }",
        ]),

        ("typescript/variable-naming",
        [
            "const total_price = 1;",
        ]),

        ("typescript/file-too-long",
        [
            "const a = 1;" + string.Concat(Enumerable.Repeat("\n", 1100)) + "const b = 2;",
        ]),

        ("typescript/function-too-long",
        [
            "function f() {" + string.Concat(Enumerable.Repeat("\n", 1100)) + " return 1; }",
        ]),

        ("typescript/collapsible-if",
        [
            "if (a) { if (b) { f(); } }",
        ]),

        ("typescript/complex-condition",
        [
            "const x = a && b || c && d || e;",
        ]),

        ("typescript/unused-private-member",
        [
            "class C { private a = 1; b() { return 2; } }",
            "class C { #a = 1; b() { return 2; } }",
        ]),

        ("typescript/too-many-parameters",
        [
            "function f(a, b, c, d, e, g, h, i) { return 1; }",
        ]),

        ("typescript/empty-block",
        [
            "if (a) { }",
            "switch (a) { }",
        ]),

        ("typescript/shadowed-variable",
        [
            "function f() { const a = 1; return () => { const a = 2; return a; }; }",
        ]),

        ("typescript/label",
        [
            "outer: for (const a of b) { for (const c of a) { if (c) { continue outer; } } }",
        ]),

        ("typescript/assignment-in-expression",
        [
            "if (a = f()) { g(); }",
            "g(a = 3);",
        ]),

        ("typescript/boolean-literal-comparison",
        [
            "if (a == true) { f(); }",
            "const b = !true;",
        ]),

        ("typescript/return-boolean-literal",
        [
            "function f(a: number) { if (a > 1) { return true; } else { return false; } }",
            "function f(a: number) { if (a > 1) { return true; } return false; }",
        ]),

        ("typescript/unused-import",
        [
            "import { a, b } from './c'; f(a);",
            "import * as x from './c';",
        ]),

        ("typescript/todo-comment",
        [
            "// TODO: later",
        ]),

        ("typescript/unused-parameter",
        [
            "function f(a: number, b: number) { return a; } f(1, 2);",
        ]),

        ("typescript/empty-function",
        [
            "function f() { }",
        ]),

        ("typescript/duplicate-string-literal",
        [
            "f('application/json'); f('application/json'); f('application/json'); f('application/json');",
        ]),

        ("typescript/nested-block",
        [
            "function f() { { g(); } }",
        ]),

        ("typescript/missing-braces",
        [
            "if (a) f();",
        ]),

        ("typescript/label-in-switch",
        [
            "switch (a) { case 1: f(); break; two: g(); break; }",
        ]),

        ("typescript/commented-out-code",
        [
            "// const total = price * count;",
            "// if (a) { b(); }",
        ]),

        ("typescript/else-if-without-else",
        [
            "if (a) { f(); } else if (b) { g(); }",
        ]),

        ("typescript/for-as-while",
        [
            "for (; a < 3;) { f(); }",
        ]),

        ("typescript/case-fallthrough",
        [
            "switch (a) { case 1: f(); case 2: g(); break; }",
        ]),

        ("typescript/small-switch",
        [
            "switch (a) { case 1: f(); break; default: g(); }",
        ]),

        ("typescript/switch-without-default",
        [
            "switch (a) { case 1: f(); break; }",
        ]),

        ("typescript/octal-literal",
        [
            "const a = 010;",
            """const a = '\101';""",
        ]),

        ("typescript/deep-nesting",
        [
            "function f() { if (a) { if (b) { if (c) { if (d) { if (e) { g(); } } } } } }",
        ]),

        ("typescript/loose-equality",
        [
            "if (a == 1) { f(); }",
        ]),

        ("typescript/public-static-field-writable",
        [
            "class C { static a = 1; }",
        ]),

        ("typescript/call-on-next-line",
        [
            "const a = b\n(c || d).e();",
        ]),

        ("typescript/too-many-switch-cases",
        [
            "switch (a) { " + string.Concat(Enumerable.Range(1, 40).Select(i => $"case {i}: break; ")) + " }",
        ]),

        ("typescript/unused-local",
        [
            "function f() { const a = 1; return 2; }",
        ]),

        ("typescript/variable-returned-at-once",
        [
            "function f() { const a = g(); return a; }",
        ]),

        ("typescript/function-in-loop",
        [
            "for (var i = 0; i < 3; i++) { setTimeout(() => f(i), 10); }",
        ]),

        ("typescript/multiline-string",
        [
            "const a = 'one \\\ntwo';",
        ]),

        ("typescript/array-constructor",
        [
            "const a = new Array(1, 2);",
        ]),

        ("typescript/wrapper-object",
        [
            "const a = new Boolean(false);",
            "function f(a: String) { return a; }",
        ]),

        ("typescript/cyclomatic-complexity",
        [
            "function f(a) { return a && a || a && a || a && a || a && a || a && a || a && a || a && a || a && a || a; }",
        ]),

        ("typescript/default-parameter-not-last",
        [
            "function f(a = 1, b: number) { return a + b; }",
        ]),

        ("typescript/nested-switch",
        [
            "switch (a) { case 1: switch (b) { case 2: f(); } }",
        ]),

        ("typescript/overwritten-assignment",
        [
            "function f() { let a = g(1); a = g(2); return a; }",
        ]),

        ("typescript/duplicate-branch",
        [
            "if (a) {\nf();\ng();\n} else if (b) {\nf();\ng();\n}",
        ]),

        ("typescript/inverted-boolean-check",
        [
            "if (!(a === b)) { f(); }",
        ]),

        ("typescript/for-counter-mismatch",
        [
            "for (let i = 0; i < 10; j++) { f(i); }",
        ]),

        ("typescript/deeply-nested-functions",
        [
            "function a() { return () => () => () => () => 1; }",
        ]),

        ("typescript/empty-class",
        [
            "class A { }",
        ]),

        ("typescript/wildcard-import",
        [
            "import * as a from './a'; a.b();",
        ]),

        ("typescript/swapped-arguments",
        [
            "function area(width: number, height: number) { return width * height; } area(height, width);",
        ]),

        ("typescript/loop-counter-changed",
        [
            "for (let i = 0; i < 9; i++) { if (a) { i = 3; } }",
        ]),

        ("typescript/setter-without-getter",
        [
            "class C { set a(v: number) { this.b = v; } }",
        ]),

        ("typescript/object-constructor",
        [
            "const a = new Object();",
        ]),

        ("typescript/lowercase-constructor",
        [
            "function person() { this.a = 1; } const p = new person();",
        ]),

        ("typescript/misleading-indentation",
        [
            "if (a)\n  f();\n  g();",
        ]),

        ("typescript/arguments-callee",
        [
            "function f() { return arguments.callee; }",
        ]),

        ("typescript/index-of-positive",
        [
            "if (a.indexOf('b') > 0) { f(); }",
        ]),

        ("typescript/useless-catch",
        [
            "try { f(); } catch (e) { throw e; }",
        ]),

        ("typescript/variable-redeclared",
        [
            "function f() { var a = 1; var a = 2; return a; }",
        ]),

        ("typescript/delete-array-element",
        [
            "const a = [1, 2]; delete a[i];",
        ]),

        ("typescript/field-could-be-readonly",
        [
            "class C { private a = 1; b() { return this.a; } }",
        ]),

        ("typescript/non-null-assertion",
        [
            "const a = b!.c;",
        ]),

        ("typescript/global-this",
        [
            "import a from 'a'; this.b = a;",
        ]),

        ("typescript/inferrable-type",
        [
            "const a: number = 1;",
        ]),

        ("typescript/nested-ternary",
        [
            "const a = b ? 1 : c ? 2 : 3;",
        ]),

        ("typescript/object-shorthand",
        [
            "const o = { a: a };",
        ]),

        ("typescript/no-var",
        [
            "var a = 1;",
        ]),

        ("typescript/string-concatenation",
        [
            "const a = 'Hello ' + b + '!';",
        ]),

        ("typescript/arguments-object",
        [
            "function f() { return arguments[0]; }",
        ]),

        ("typescript/invariant-return",
        [
            "function f(a: number) { if (a) { return 3; } g(); return 3; }",
        ]),

        ("typescript/prototype-assignment",
        [
            "A.prototype.b = function () { return 1; };",
        ]),

        ("typescript/require-import",
        [
            "import a from 'a'; const b = require('b');",
        ]),

        ("typescript/redundant-jump",
        [
            "function f() { g(); return; }",
        ]),

        ("typescript/literal-thrown",
        [
            "throw 'failed';",
            "throw { code: 1 };",
        ]),

        ("typescript/void-operator",
        [
            "const a = void f();",
        ]),

        ("typescript/inconsistent-return",
        [
            "function f(a) { if (a) { return; } return a.b + 1; }",
        ]),

        ("typescript/duplicate-import",
        [
            "import { a } from 'x'; import { b } from 'x'; f(a, b);",
        ]),

        ("typescript/joined-conditionals",
        [
            "if (a) {\nf();\n} if (b) {\ng();\n}",
        ]),

        ("typescript/empty-interface",
        [
            "interface A { }",
        ]),

        ("typescript/unused-collection",
        [
            "function f() { const a = []; a.push(1); }",
        ]),

        ("typescript/misleading-mutation",
        [
            "const b = a.reverse();",
        ]),

        ("typescript/await-on-value",
        [
            "async function f() { await [g(), h()]; }",
        ]),

        ("typescript/overloads-apart",
        [
            "interface A { b(): void; c(): void; b(x: number): void; }",
        ]),

        ("typescript/angle-bracket-cast",
        [
            "const a = <B>c;",
        ]),

        ("typescript/index-loop",
        [
            "for (let i = 0; i < a.length; i++) { f(a[i]); }",
        ]),

        ("typescript/for-in-on-array",
        [
            "const a = [1, 2]; for (const b in a) { f(b); }",
        ]),

        ("typescript/sparse-array",
        [
            "const a = [1, , 2];",
        ]),

        ("typescript/identical-functions",
        [
            "function a(x) {\nf(x);\ng(x);\n}\nfunction b(x) {\nf(x);\ng(x);\n}",
        ]),

        ("typescript/module-keyword",
        [
            "module A { export const b = 1; }",
        ]),

        ("typescript/this-alias",
        [
            "function f() { const self = this; g(function () { self.a(); }); }",
        ]),

        ("typescript/await-returned",
        [
            "async function f() { return await g(); }",
        ]),

        ("typescript/default-case-in-the-middle",
        [
            "switch (a) { case 1: f(); break; default: g(); break; case 2: h(); }",
        ]),

        ("typescript/in-on-array",
        [
            "if (a in ['x', 'y']) { f(); }",
        ]),

        ("typescript/duplicate-type-constituent",
        [
            "type A = string | number | string;",
            "type A = string | any;",
        ]),

        ("typescript/long-union",
        [
            "function f(a: 1 | 2 | 3 | 4) { return a; }",
        ]),

        ("typescript/undefined-argument",
        [
            "function f(a: number, b?: number) { return a; } f(1, undefined);",
        ]),

        ("typescript/nested-template",
        [
            "const a = `x ${`y ${b}`}`;",
        ]),

        ("typescript/promise-constructor-wrapper",
        [
            "const p = new Promise((resolve) => resolve(1));",
        ]),

        ("typescript/optional-undefined",
        [
            "interface A { b?: string | undefined; }",
        ]),

        ("typescript/regexp-constructor",
        [
            "const a = new RegExp('a+');",
        ]),

        ("typescript/redundant-boolean-cast",
        [
            "if (!!a) { f(); }",
            "const b = Boolean(a) ? 1 : 2;",
        ]),

        ("typescript/computed-enum-member",
        [
            "enum A { B = f() }",
        ]),

        ("typescript/starts-with",
        [
            "if (a.indexOf('b') === 0) { f(); }",
            "if (/^ab/.test(a)) { f(); }",
        ]),

        ("typescript/redundant-type-alias",
        [
            "type Id = string;",
        ]),

        ("typescript/this-return-type",
        [
            "class A { b(): A { this.c = 1; return this; } }",
        ]),

        ("typescript/misleading-non-null",
        [
            "if (a! == b) { f(); }",
            "const c = a?.b!;",
        ]),

        ("typescript/pointless-type-constraint",
        [
            "function f<T extends unknown>(a: T) { return a; }",
        ]),

        ("typescript/mixed-enum",
        [
            "enum A { B, C = 5, D }",
            "enum A { B = 1, C = 'c' }",
        ]),

        ("typescript/duplicate-enum-value",
        [
            "enum A { B = 1, C = 1 }",
        ]),

        ("typescript/optional-chain",
        [
            "if (a && a.b) { f(); }",
            "a && a.b();",
        ]),

        ("typescript/as-const",
        [
            "const a = 'x' as 'x';",
        ]),

        ("typescript/match-instead-of-exec",
        [
            "const a = b.match(/c/);",
        ]),

        ("typescript/function-type",
        [
            "interface F { (a: string): void; }",
        ]),

        ("typescript/nullish-coalescing",
        [
            "const a = b != null ? b : c;",
        ]),

        ("typescript/constructor-returns-value",
        [
            "class A { constructor() { return b; } }",
        ]),

        ("typescript/useless-bind",
        [
            "const a = (() => 1).bind(this);",
        ]),

        ("typescript/native-prototype-extended",
        [
            "Array.prototype.last = function () { return 1; };",
        ]),

        ("typescript/needless-ternary",
        [
            "const a = b ? true : false;",
            "const a = b ? b : c;",
        ]),

        ("typescript/undefined-initializer",
        [
            "let a = undefined;",
        ]),

        ("typescript/useless-constructor",
        [
            "class A { constructor() { } b = 1; }",
            "class A extends B { constructor(...args) { super(...args); } }",
        ]),

        ("typescript/useless-rename",
        [
            "import { a as a } from 'b'; f(a);",
        ]),

        ("typescript/has-own",
        [
            "if (a.hasOwnProperty(b)) { f(); }",
        ]),

        ("typescript/proto-property",
        [
            "const a = b.__proto__;",
        ]),

        ("typescript/lonely-if",
        [
            "if (a) { f(); } else { if (b) { g(); } }",
        ]),

        ("typescript/object-spread",
        [
            "const a = Object.assign({}, b);",
        ]),

        ("typescript/spread-instead-of-apply",
        [
            "Math.max.apply(null, a);",
            "a.push.apply(a, b);",
        ]),

        ("typescript/literal-rejected",
        [
            "const p = Promise.reject('no');",
        ]),

        ("typescript/useless-call",
        [
            "f.call(undefined, a);",
            "a.b.call(a, c);",
        ]),

        ("typescript/self-comparison-for-nan",
        [
            "if (a !== a) { f(); }",
        ]),

        ("typescript/declaration-in-case",
        [
            "switch (a) { case 1: const b = 2; f(b); break; }",
        ]),

        ("typescript/absolute-import",
        [
            "import a from '/home/me/a'; f(a);",
        ]),

        ("typescript/mutable-export",
        [
            "export let a = 1;",
        ]),

        ("typescript/async-in-constructor",
        [
            "class A { constructor() { f().then((b) => { this.b = b; }); } }",
        ]),

        ("typescript/async-without-await",
        [
            "async function f() { return 1; }",
        ]),

        ("typescript/comma-operator",
        [
            "a = (f(), 1);",
        ]),

        ("typescript/increment-in-expression",
        [
            "f(a++);",
        ]),

        ("typescript/inequality-in-for",
        [
            "for (let i = 0; i !== 10; i += 3) { f(i); }",
        ]),

        ("typescript/nested-promise",
        [
            "f().then((a) => g(a).then((b) => h(b)));",
        ]),

        ("typescript/await-in-loop",
        [
            "async function f() { for (const a of b) { await g(a); } }",
        ]),

        ("typescript/lodash-default-import",
        [
            "import _ from 'lodash'; _.map(a);",
        ]),

        ("typescript/memoize-key",
        [
            "import { memoize } from 'lodash'; const f = memoize((a, b) => a + b);",
        ]),

        ("typescript/cognitive-complexity",
        [
            "function f(a) { if (a) { if (a.b) { if (a.c) { if (a.d) { if (a.e) { if (a.f) { g(); } } } } } } }",
        ]),

        ("typescript/exclusive-test",
        [
            "it.only('a', () => { expect(f()).toBe(1); });",
            "fdescribe('a', () => { it('b', () => { expect(f()).toBe(1); }); });",
        ]),

        ("typescript/skipped-test",
        [
            "it.skip('a', () => { expect(f()).toBe(1); });",
        ]),

        ("typescript/assertion-on-itself",
        [
            "it('a', () => { expect(b).toBe(b); });",
        ]),

        ("typescript/constant-assertion",
        [
            "it('a', () => { expect(true).toBe(true); });",
        ]),

        ("typescript/test-without-assertion",
        [
            "it('a', () => { f(); });",
        ]),

        ("typescript/incomplete-assertion",
        [
            "it('a', () => { expect(f()); });",
            "it('a', () => { expect(f()).toBeTruthy; });",
        ]),

        ("typescript/sleep-in-test",
        [
            "it('a', () => { cy.wait(1000); expect(b).toBe(1); });",
            "it('a', async () => { await new Promise((r) => setTimeout(r, 500)); expect(b).toBe(1); });",
        ]),

        ("typescript/test-file-without-tests",
        [
            "describe('a', () => { const b = 1; });",
        ]),

        ("typescript/swapped-assertion-arguments",
        [
            "it('a', () => { assert.equal(1, f()); });",
        ]),

        ("typescript/specific-assertion",
        [
            "it('a', () => { expect(b.length).toBe(1); });",
            "it('a', () => { expect(b === c).toBe(true); });",
        ]),

        ("typescript/any-error-expected",
        [
            "it('a', () => { expect(() => f()).toThrow(); });",
        ]),

        ("typescript/test-retries",
        [
            "jest.retryTimes(3);",
        ]),

        ("typescript/code-after-done",
        [
            "it('a', (done) => { f(() => { done(); expect(b).toBe(1); }); });",
        ]),

        ("typescript/duplicate-test-title",
        [
            "it('a', () => { expect(f()).toBe(1); }); it('a', () => { expect(g()).toBe(1); });",
        ]),

        ("typescript/empty-test-title",
        [
            "it('', () => { expect(f()).toBe(1); });",
        ]),

        ("typescript/hook-after-tests",
        [
            "describe('s', () => { it('a', () => { expect(f()).toBe(1); }); beforeEach(() => { g(); }); });",
        ]),

        ("typescript/assertion-outside-test",
        [
            "describe('s', () => { expect(f()).toBe(1); it('a', () => { expect(g()).toBe(1); }); });",
        ]),

        ("typescript/async-suite",
        [
            "describe('s', async () => { const a = await f(); it('a', () => { expect(a).toBe(1); }); });",
        ]),

        ("typescript/unawaited-assertion",
        [
            "it('a', () => { expect(f()).resolves.toBe(1); });",
        ]),

        ("typescript/debug-command-in-test",
        [
            "screen.debug();",
        ]),

        ("typescript/done-and-promise",
        [
            "it('a', async (done) => { await f(); done(); });",
        ]),

        ("typescript/interpolated-snapshot",
        [
            "it('a', () => { expect(b).toMatchInlineSnapshot(`x ${c}`); });",
        ]),

        ("typescript/empty-test-data",
        [
            "it.each([])('a %s', (b) => { expect(b).toBe(1); });",
        ]),

        ("typescript/throwing-assertion-without-function",
        [
            "it('a', () => { expect(async () => { await f(); }).toThrow(); });",
        ]),

        ("typescript/duplicate-test-case",
        [
            "it.each([1, 2, 1])('a %s', (b) => { expect(b).toBe(1); });",
        ]),

        ("typescript/mock-inside-function",
        [
            "it('a', () => { vi.mock('./b'); expect(f()).toBe(1); });",
        ]),

        ("typescript/network-idle-wait",
        [
            "await page.waitForLoadState('networkidle');",
        ]),

        ("typescript/forced-interaction",
        [
            "await page.click('#a', { force: true });",
        ]),

        ("typescript/combined-assertion",
        [
            "it('a', () => { expect(b && c).toBe(true); });",
        ]),

        ("typescript/act-around-testing-library",
        [
            "act(() => { render(b); });",
        ]),

        ("typescript/global-regex-in-query",
        [
            "screen.getByText(/save/gi);",
        ]),

        ("typescript/side-effect-in-wait-for",
        [
            "await waitFor(() => { fireEvent.click(b); expect(c).toBe(1); });",
        ]),

        ("typescript/promise-to-fire-event",
        [
            "fireEvent.click(screen.findByRole('button'));",
        ]),

        ("typescript/unawaited-query",
        [
            "import { screen } from '@testing-library/react'; it('a', () => { screen.findByText('b'); });",
        ]),

        ("typescript/awaited-synchronous-query",
        [
            "await screen.getByText('a');",
        ]),

        ("typescript/wait-for-removed-getter",
        [
            "await waitFor(() => expect(screen.getByText('a')).not.toBeInTheDocument());",
        ]),

        ("typescript/get-by-in-wait-for",
        [
            "await waitFor(() => screen.getByText('a'));",
        ]),

        ("typescript/cypress-non-retryable",
        [
            "cy.get('a').then((b) => { expect(b).to.have.length(1); });",
        ]),

        ("typescript/render-without-result",
        [
            "class A extends React.Component { render() { f(); } }",
        ]),

        ("typescript/comment-in-jsx-text",
        [
            "function A() { return <div>/* hidden */</div>; }",
        ]),

        ("typescript/number-rendered-by-condition",
        [
            "function A() { return <div>{b.length && <B />}</div>; }",
        ]),

        ("typescript/conditional-hook",
        [
            "import { useState } from 'react'; function A({ b }) { if (b) { useState(1); } return null; }",
            "import { useState } from 'react'; function A({ b }) { if (b) { return null; } const c = useState(1); return c; }",
        ]),

        ("typescript/state-set-while-rendering",
        [
            "import { useState } from 'react'; function A() { const [b, setB] = useState(1); setB(2); return b; }",
        ]),

        ("typescript/state-set-to-itself",
        [
            "import { useState } from 'react'; function A() { const [b, setB] = useState(1); return () => setB(b); }",
        ]),

        ("typescript/missing-key",
        [
            "function A() { return <ul>{b.map((c) => <li>{c}</li>)}</ul>; }",
        ]),

        ("typescript/nested-component",
        [
            "function A() { const B = () => <b />; return <B />; }",
        ]),

        ("typescript/index-as-key",
        [
            "function A() { return <ul>{b.map((c, i) => <li key={i}>{c}</li>)}</ul>; }",
        ]),

        ("typescript/function-in-jsx-prop",
        [
            "function A() { return <B onClick={() => f()} />; }",
        ]),

        ("typescript/unstable-context-value",
        [
            "function A() { return <C.Provider value={{ b: 1 }}><B /></C.Provider>; }",
        ]),

        ("typescript/state-mutated",
        [
            "import React from 'react'; class A extends React.Component { b() { this.state.c = 1; } }",
        ]),

        ("typescript/unknown-jsx-attribute",
        [
            """import React from 'react'; function A() { return <div class="a">b</div>; }""",
        ]),

        ("typescript/children-prop",
        [
            "function A() { return <B children={c} />; }",
        ]),

        ("typescript/useless-fragment",
        [
            "function A() { return <><B /></>; }",
        ]),

        ("typescript/render-result-used",
        [
            "const a = ReactDOM.render(b, c);",
        ]),

        ("typescript/state-naming",
        [
            "const [a, change] = useState(1);",
        ]),

        ("typescript/state-from-previous-state",
        [
            "class A extends React.Component { b() { this.setState({ c: this.state.c + 1 }); } }",
        ]),

        ("typescript/this-in-function-component",
        [
            "function A(props) { return <b c={this.props.d} />; }",
        ]),

        ("typescript/writable-props",
        [
            "function A({ b }: { b: string }) { return <c d={b} />; }",
        ]),

        ("typescript/children-with-inner-html",
        [
            "function A() { return <div dangerouslySetInnerHTML={{ __html: B }}>c</div>; }",
        ]),

        ("typescript/should-update-in-pure-component",
        [
            "class A extends React.PureComponent { shouldComponentUpdate() { return b; } }",
        ]),

        ("typescript/component-naming",
        [
            "function A() { return <My_Widget />; }",
        ]),

        ("typescript/old-react-api",
        [
            "class A extends React.Component { componentWillMount() { this.b = 1; } }",
            """function A() { return <b ref="c" />; }""",
        ]),

        ("typescript/debounce-while-rendering",
        [
            "import debounce from 'lodash/debounce'; function A() { const b = debounce(c, 10); return <d onClick={b} />; }",
        ]),

        ("typescript/empty-lifecycle-method",
        [
            "@Component({}) class A { ngOnInit() { } }",
        ]),

        ("typescript/missing-lifecycle-interface",
        [
            "@Component({}) class A { ngOnInit() { this.b = 1; } }",
        ]),

        ("typescript/not-standalone",
        [
            "@Component({ standalone: false }) class A { b = 1; }",
        ]),

        ("typescript/aliased-binding",
        [
            "@Component({}) class A { @Input('c') b = 1; }",
        ]),

        ("typescript/bindings-in-metadata",
        [
            "@Component({ inputs: ['a'] }) class A { a = 1; }",
        ]),

        ("typescript/output-naming",
        [
            "@Component({}) class A { @Output() click = new EventEmitter(); }",
            "@Component({}) class A { onSaved = output(); }",
        ]),

        ("typescript/pipe-without-interface",
        [
            "@Pipe({ name: 'a' }) class A { transform(b: string) { return b; } }",
        ]),

        ("typescript/invalid-regex",
        [
            "const a = new RegExp('(b');",
        ]),

        ("typescript/empty-regex-class",
        [
            "const a = /b[]/;",
        ]),

        ("typescript/regex-matches-nothing-repeated",
        [
            "const a = /(?:b*c?)*/;",
        ]),

        ("typescript/complex-regex",
        [
            "const a = /(?:(?:(?:a|b)+|(?:c|d)*)+|(?:(?:e|f)?|[g-i]+)*)+x*y*z*/;",
        ]),

        ("typescript/mixed-regex-anchors",
        [
            "const a = /^b|c|d$/;",
        ]),

        ("typescript/unused-regex-group-name",
        [
            """const m = /(?<year>\d+)/.exec(a); f(m[1]);""",
        ]),

        ("typescript/unicode-regex-without-flag",
        [
            """const a = /\p{L}+/;""",
        ]),

        ("typescript/combined-character-in-class",
        [
            "const a = /[👍🏽]/u;",
        ]),

        ("typescript/duplicate-in-regex-class",
        [
            "const a = /[a-zb]/;",
        ]),

        ("typescript/useless-lazy-quantifier",
        [
            "const a = /b.*?/;",
        ]),

        ("typescript/regex-single-character-alternatives",
        [
            "const a = /(?:b|c|d)/;",
        ]),

        ("typescript/empty-regex-alternative",
        [
            "const a = /(?:b||c)/;",
        ]),

        ("typescript/control-character-in-regex",
        [
            """const a = /b\x08c/;""",
        ]),

        ("typescript/repeated-spaces-in-regex",
        [
            "const a = /b   c/;",
        ]),

        ("typescript/replacement-group-missing",
        [
            "a.replace(/(b)c/, '$2');",
        ]),

        ("typescript/empty-regex-group",
        [
            "const a = /b()/;",
        ]),

        ("typescript/global-regex-state",
        [
            "const re = /b/g; if (re.test(a)) { f(); }",
            "while ((m = /b/g.exec(a))) { f(m); }",
        ]),

        ("typescript/verbose-regex",
        [
            "const a = /[0-9]{1,}/;",
        ]),

        ("typescript/regex-single-character-class",
        [
            "const a = /[b]c/;",
        ]),

        ("typescript/useless-escape",
        [
            """const a = 'b\d';""",
            """const a = /b\:/;""",
        ]),

        ("typescript/click-without-key",
        [
            "function A() { return <div onClick={f}>b</div>; }",
        ]),

        ("typescript/table-without-headers",
        [
            "function A() { return <table><tr><td>b</td></tr></table>; }",
        ]),

        ("typescript/button-without-type",
        [
            "function A() { return <form><button onClick={f}>b</button></form>; }",
        ]),

        ("typescript/missing-alt",
        [
            "function A() { return <img src={b} />; }",
        ]),

        ("typescript/missing-frame-title",
        [
            "function A() { return <iframe src={b} />; }",
        ]),

        ("typescript/media-without-captions",
        [
            "function A() { return <video src={b} />; }",
        ]),

        ("typescript/missing-lang",
        [
            "function A() { return <html><body /></html>; }",
        ]),

        ("typescript/object-without-content",
        [
            "function A() { return <object data={b} />; }",
        ]),

        ("typescript/invalid-aria-value",
        [
            """function A() { return <div aria-hidden="yes">b</div>; }""",
            """function A() { return <div aria-labeledby="c">b</div>; }""",
        ]),

        ("typescript/missing-aria-property",
        [
            """function A() { return <div role="checkbox" tabIndex={0}>b</div>; }""",
        ]),

        ("typescript/unsupported-aria-property",
        [
            """function A() { return <li aria-checked="true">b</li>; }""",
        ]),

        ("typescript/prefer-native-element",
        [
            """function A() { return <div role="button">b</div>; }""",
        ]),

        ("typescript/invalid-aria-role",
        [
            """function A() { return <div role="buton">b</div>; }""",
        ]),

        ("typescript/redundant-role",
        [
            """function A() { return <button role="button">b</button>; }""",
        ]),

        ("typescript/aria-activedescendant-not-focusable",
        [
            "function A() { return <div aria-activedescendant={b}>c</div>; }",
        ]),

        ("typescript/aria-hidden-focusable",
        [
            """function A() { return <button aria-hidden="true">b</button>; }""",
        ]),

        ("typescript/missing-link-name",
        [
            "function A() { return <a href={b}></a>; }",
        ]),

        ("typescript/invalid-autocomplete",
        [
            """function A() { return <input autoComplete="mail" />; }""",
        ]),

        ("typescript/positive-tabindex",
        [
            "function A() { return <div tabIndex={3}>b</div>; }",
        ]),

        ("typescript/interactive-role-on-structure",
        [
            """function A() { return <h2 role="button">b</h2>; }""",
            """function A() { return <button role="listitem">b</button>; }""",
        ]),

        ("typescript/link-as-button",
        [
            """function A() { return <a href="#" onClick={f}>b</a>; }""",
        ]),

        ("typescript/tabindex-on-static-element",
        [
            "function A() { return <div tabIndex={0}>b</div>; }",
        ]),

        ("typescript/access-key",
        [
            """function A() { return <button accessKey="s">b</button>; }""",
        ]),

        ("typescript/empty-heading",
        [
            "function A() { return <h2></h2>; }",
        ]),

        ("typescript/redundant-alt",
        [
            """function A() { return <img src={b} alt="Photo of a cat" />; }""",
        ]),

        ("typescript/role-without-focus",
        [
            """function A() { return <div role="button" onClick={f} onKeyDown={g}>b</div>; }""",
        ]),

        ("typescript/label-without-control",
        [
            "function A() { return <label>b</label>; }",
        ]),

        ("typescript/autofocus",
        [
            "function A() { return <input autoFocus />; }",
        ]),

        ("typescript/scope-on-cell",
        [
            """function A() { return <td scope="col">b</td>; }""",
        ]),

        ("typescript/constant-reassigned",
        [
            "const a = 1; a = 2;",
            "import { b } from 'c'; b++;",
        ]),

        ("typescript/loop-with-several-jumps",
        [
            "for (const a of b) { if (a) { continue; } if (c) { break; } d(a); }",
        ]),

        ("typescript/magic-number",
        [
            "function f(a) { return a * 37; }",
        ]),

        ("typescript/undefined-assigned",
        [
            "let a = undefined;",
        ]),

        ("typescript/flag-parameter",
        [
            "function f(a: boolean) { if (a) { b(); } else { c(); } }",
        ]),

        ("typescript/prefer-destructuring",
        [
            "const a = b.a;",
        ]),

        ("typescript/repeated-union-type",
        [
            "let a: string | number | Date; let b: string | number | Date; let c: string | number | Date;",
        ]),

        ("typescript/optional-boolean-parameter",
        [
            "function f(a?: boolean) { b(a); }",
        ]),

        ("typescript/unused-prop",
        [
            "interface Props { a: string; b: string } function C({ a }: Props) { return <p>{a}</p>; }",
        ]),

        ("typescript/jsx-lost-space",
        [
            "function f() { return <p>\n  Read the\n  <a href=\"/b\">manual</a>\n</p>; }",
        ]),

        ("typescript/roundabout-date-copy",
        [
            "const a = new Date(b.getTime());",
        ]),

        ("typescript/mixed-spread-types",
        [
            "const a = [...(b ? [c] : '')];",
        ]),

        ("typescript/needlessly-nested-function",
        [
            "function f(a) { function g(b) { return b + 1; } return g(a); }",
        ]),

        ("typescript/error-without-message",
        [
            "function f() { throw new Error(); }",
        ]),

        ("typescript/builtin-without-new",
        [
            "const a = Date();",
        ]),

        ("typescript/blanket-eslint-disable",
        [
            "// eslint-disable-next-line\nf();",
        ]),

        ("typescript/anonymous-default-export",
        [
            "export default () => { a(); };",
        ]),

        ("typescript/for-each-call",
        [
            "a.forEach(b => c(b));",
        ]),

        ("typescript/this-argument",
        [
            "a.map(function (b) { return b; }, this);",
        ]),

        ("typescript/member-of-await",
        [
            "async function f() { return (await g()).data; }",
        ]),

        ("typescript/instanceof-builtin",
        [
            "if (a instanceof Array) { b(); }",
        ]),

        ("typescript/roundabout-default-import",
        [
            "import { default as a } from 'b';",
        ]),

        ("typescript/negated-condition",
        [
            "if (!a) { b(); } else { c(); }",
        ]),

        ("typescript/object-as-default",
        [
            "function f(a = { b: 1 }) { c(a); }",
        ]),

        ("typescript/promise-of-one",
        [
            "async function f() { await Promise.all([a()]); }",
        ]),

        ("typescript/typeof-undefined",
        [
            "if (typeof a.b === 'undefined') { c(); }",
        ]),

        ("typescript/empty-spread-fallback",
        [
            "const a = { ...(b || {}) };",
        ]),

        ("typescript/redundant-length-check",
        [
            "if (a.length > 0 && a.some(b)) { c(); }",
        ]),

        ("typescript/promise-in-async",
        [
            "async function f() { return Promise.resolve(1); }",
        ]),

        ("typescript/useless-spread",
        [
            "const a = new Set([...b]);",
            "const a = [...[1, 2], 3];",
        ]),

        ("typescript/number-without-separators",
        [
            "const a = 10000000;",
        ]),

        ("typescript/filter-first",
        [
            "const a = b.filter(c => c.d)[0];",
        ]),

        ("typescript/roundabout-flat",
        [
            "const a = [].concat(...b);",
        ]),

        ("typescript/map-then-flat",
        [
            "const a = b.map(c => c.d).flat();",
        ]),

        ("typescript/find-index-of-value",
        [
            "const a = b.findIndex(c => c === d);",
        ]),

        ("typescript/search-for-existence",
        [
            "if (a.filter(b => b.c).length > 0) { d(); }",
        ]),

        ("typescript/index-from-end",
        [
            "const a = b[b.length - 1];",
        ]),

        ("typescript/file-reader",
        [
            "const r = new FileReader(); r.readAsText(a);",
        ]),

        ("typescript/constant-set-in-constructor",
        [
            "class A { constructor() { this.b = 0; } }",
        ]),

        ("typescript/char-code",
        [
            "const a = b.charCodeAt(0);",
        ]),

        ("typescript/roundabout-now",
        [
            "const a = new Date().getTime();",
        ]),

        ("typescript/default-set-in-body",
        [
            "function f(a?: string) { a = a ?? 'b'; c(a); }",
        ]),

        ("typescript/data-attribute-access",
        [
            "const a = b.getAttribute('data-id');",
        ]),

        ("typescript/remove-child",
        [
            "a.parentNode.removeChild(a);",
        ]),

        ("typescript/import-then-export",
        [
            "import { a } from 'b'; export { a };",
        ]),

        ("typescript/window-global",
        [
            "window.a = 1;",
        ]),

        ("typescript/index-of-for-existence",
        [
            "if (a.indexOf(b) !== -1) { c(); }",
        ]),

        ("typescript/ternary-as-min-max",
        [
            "const a = b > c ? b : c;",
        ]),

        ("typescript/bitwise-truncation",
        [
            "const a = ~~b;",
        ]),

        ("typescript/legacy-dom-insertion",
        [
            "a.insertBefore(b, c);",
        ]),

        ("typescript/roundabout-math",
        [
            "const a = Math.sqrt(b * b + c * c);",
        ]),

        ("typescript/wrapped-conversion",
        [
            "const a = b.filter(c => Boolean(c));",
        ]),

        ("typescript/length-minus-index",
        [
            "const a = b.slice(b.length - 2);",
        ]),

        ("typescript/node-protocol",
        [
            "import fs from 'fs';",
        ]),

        ("typescript/global-number-check",
        [
            "if (isNaN(a)) { b(); }",
        ]),

        ("typescript/borrowed-method",
        [
            "const a = [].slice.call(b);",
        ]),

        ("typescript/match-as-test",
        [
            "if (a.match(/b/)) { c(); }",
        ]),

        ("typescript/array-as-set",
        [
            "const a = [1, 2, 3, 4, 5]; if (a.includes(b)) { c(); }",
        ]),

        ("typescript/set-copied-for-size",
        [
            "const a = [...new Set(b)].length;",
        ]),

        ("typescript/repeated-push",
        [
            "a.push(1); a.push(2);",
        ]),

        ("typescript/escaped-backslashes",
        [
            """const a = 'c:\\b\\c';""",
        ]),

        ("typescript/global-replace",
        [
            "const a = b.replace(/-/g, '');",
        ]),

        ("typescript/trim-left-right",
        [
            "const a = b.trimLeft();",
        ]),

        ("typescript/clone-through-json",
        [
            "const a = JSON.parse(JSON.stringify(b));",
        ]),

        ("typescript/generic-error-for-type",
        [
            "function f(a) { if (typeof a !== 'string') { throw new Error('No text'); } }",
        ]),

        ("typescript/empty-import",
        [
            "import {} from 'a';",
        ]),

        ("typescript/lodash-for-native",
        [
            "const a = _.map(b, c);",
        ]),

        ("typescript/shallow-clone-mutated",
        [
            "const a = _.clone(b); a.c.d = 1;",
        ]),

        ("typescript/jquery-for-native",
        [
            "const a = $.trim(b);",
        ]),

        ("typescript/axios-for-native",
        [
            "axios.all([a, b]);",
        ]),

        ("typescript/test-timeout-disabled",
        [
            "it('a', function () { this.timeout(0); expect(b()).toBe(1); });",
        ]),

        ("typescript/ambiguous-link",
        [
            """function f() { return <p><a href="/b">More</a><a href="/c">More</a></p>; }""",
        ]),

        ("typescript/hardcoded-wallet-phrase",
        [
            "const mnemonic = 'one two three four five six seven eight nine ten eleven twelve';",
        ]),
    ];

    private static readonly (string Rule, string[] Snippets)[] SonarQubeNearMisses =
    [
        ("typescript/jump-in-finally",
        [
            "function f() { try { return g(); } finally { h(() => { return 1; }); for (const a of b) { break; } } }",
        ]),

        ("typescript/parameter-overwritten",
        [
            "function f(a: number, b: number) { a = a ?? 3; return a; }",
        ]),

        ("typescript/float-equality",
        [
            "const a = b + c === 0.5; const d = b === 0.3; const e = b + 1 === 3;",
        ]),

        ("typescript/with-statement",
        [
            "const { b } = a;",
        ]),

        ("typescript/bitwise-condition",
        [
            "if ((a & 4) !== 0 && b < 2) { c(); }",
        ]),

        ("typescript/duplicate-member",
        [
            "class C { static f() { return 1; } f() { return 2; } get a() { return 1; } set a(v) { this.b = v; } } const o = { a: 1, ...p, [k]: 2, [k]: 3 };",
        ]),

        ("typescript/for-in-without-filter",
        [
            "for (const k in o) { if (Object.hasOwn(o, k)) { f(o[k]); } } for (const k of o) { f(k); }",
        ]),

        ("typescript/self-assignment",
        [
            "a = b; a[f()] = a[f()]; window.location.href = window.location.href;",
        ]),

        ("typescript/single-iteration-loop",
        [
            "while (a) { if (f()) { continue; } break; } for (const x of y) { return x; }",
        ]),

        ("typescript/unreachable-code",
        [
            "function f() { return g(); function g() { return 1; } } function h(a: number) { if (a) { return 1; } return 2; }",
        ]),

        ("typescript/identical-operands",
        [
            "if (a === b) { c(); } const n = x !== x; const s = a + a; const m = 1 << 1; const r = f() - f();",
        ]),

        ("typescript/dropped-object",
        [
            "const d = new Date(); new Chart(ctx, {});",
        ]),

        ("typescript/repeated-condition",
        [
            "if (a === 1) { f(); } else if (a === 2) { g(); } switch (a) { case 1: f(); break; case 2: g(); break; }",
        ]),

        ("typescript/useless-increment",
        [
            "let n = 0; function f() { return n++; } function g(i: number) { return ++i; }",
        ]),

        ("typescript/reserved-name-bound",
        [
            "const a = undefined; f(NaN); function g(x = undefined) { return arguments; }",
        ]),

        ("typescript/infinite-loop",
        [
            "while (true) { if (f()) { break; } } for (let i = 0; i < 3; i++) { f(); } async function g() { while (true) { await h(); } }",
        ]),

        ("typescript/ignored-result",
        [
            "const n = name.trim(); list.push(1); this.trim(); router.replace('/a');",
        ]),

        ("typescript/wrong-loop-direction",
        [
            "for (let i = 0; i < 10; i++) { f(i); } for (let i = 9; i >= 0; i--) { f(i); }",
        ]),

        ("typescript/null-dereference",
        [
            "if (a !== null && a.length > 0) { f(); } if (a === null || a.length > 0) { f(); } if (a === null && b.length) { f(); }",
        ]),

        ("typescript/builtin-overwritten",
        [
            "const Promise1 = 1; array = []; let Map; Map = 3;",
        ]),

        ("typescript/parseint-without-radix",
        [
            "const a = parseInt(b, 10); const c = parseFloat(b);",
        ]),

        ("typescript/setter-returns-value",
        [
            "class C { set a(v: number) { if (!v) { return; } this.b = v; } get a() { return this.b; } }",
        ]),

        ("typescript/nan-comparison",
        [
            "if (Number.isNaN(a)) { f(NaN); }",
        ]),

        ("typescript/reversed-operator",
        [
            "a += 1; a = -1; a =-1; a = +b;",
        ]),

        ("typescript/sort-without-compare",
        [
            "const a = ['b', 'a'].sort(); function f(ids: number[]) { return ids.sort((x, y) => x - y); }",
        ]),

        ("typescript/new-on-function",
        [
            "const a = Symbol('x'); const b = new Map();",
        ]),

        ("typescript/delete-on-variable",
        [
            "delete a.b; delete a[b];",
        ]),

        ("typescript/generator-without-yield",
        [
            "function* f() { yield 1; } function* h() { } class C { m() { g(); } }",
        ]),

        ("typescript/several-values-in-case",
        [
            "switch (a) { case 1: case 2: f(); } switch (true) { case a || b: f(); }",
        ]),

        ("typescript/foreach-result-used",
        [
            "b.forEach((x) => f(x)); const a = b.map((x) => x + 1);",
        ]),

        ("typescript/in-on-primitive",
        [
            "if ('a' in o) { f(); }",
        ]),

        ("typescript/template-in-plain-string",
        [
            "const name = 'a'; const b = `Hello ${name}`; const c = 'costs ${amount}';",
        ]),

        ("typescript/callback-without-return",
        [
            "const a = b.map((x) => { return x + 1; }); b.forEach((x) => { f(x); }); const c = b.map((x) => x + 1);",
        ]),

        ("typescript/empty-destructuring",
        [
            "const { b = {} } = a; function f({ c }) { return c; }",
        ]),

        ("typescript/negated-left-operand",
        [
            "if (!(a in b)) { f(); }",
        ]),

        ("typescript/missing-super-call",
        [
            "class A extends B { constructor() { super(); this.a = 1; } } class C { constructor() { this.a = 1; } }",
        ]),

        ("typescript/same-branches",
        [
            "const a = b ? 1 : 2; if (a) { f(); } else if (b) { f(); } switch (a) { case 1: f(); break; case 2: f(); break; }",
        ]),

        ("typescript/pointless-length-check",
        [
            "if (a.length > 0) { f(); } if (a.offset >= 0) { f(); }",
        ]),

        ("typescript/error-not-thrown",
        [
            "if (!a) { throw new Error('no a'); } const e = new Error('x');",
        ]),

        ("typescript/constructor-in-interface",
        [
            "interface A { new (): A; m(): void; } class B { constructor() { this.a = 1; } }",
        ]),

        ("typescript/invalid-typeof",
        [
            "if (typeof a === 'string') { f(); } if (typeof a === typeof b) { f(); }",
        ]),

        ("typescript/element-overwritten",
        [
            "a[0] = 1; a[1] = 2; a[i++] = 1; a[i++] = 2; a[3] = 1; a[3] = a[3] + 1;",
        ]),

        ("typescript/empty-collection-read",
        [
            "function f() { const a: string[] = []; a.push('b'); for (const x of a) { g(x); } } function h() { const a = []; return a; }",
        ]),

        ("typescript/accessor-of-another-field",
        [
            "class C { private _a = 1; private _b = 2; get a() { return this._a; } get b() { return this._b; } get total() { return this._a; } }",
        ]),

        ("typescript/pointless-intersection",
        [
            "type A = B & C; type D = string & {};",
        ]),

        ("typescript/then-property",
        [
            "const a = { next() { return 1; } }; p.then(() => 1); const s = { then: 'x' };",
        ]),

        ("typescript/recursive-accessor",
        [
            "class C { get a() { return this._a; } set a(v: number) { if (v !== this.a) { this._a = v; } } }",
        ]),

        ("typescript/function-reference-in-iterator",
        [
            "const a = b.map(Number); const c = b.map((x) => parseInt(x, 10));",
        ]),

        ("typescript/get-with-body",
        [
            "fetch('/a', { method: 'POST', body: JSON.stringify(b) }); fetch('/a', { method: 'GET' });",
        ]),

        ("typescript/negated-equality-operand",
        [
            "if (a !== 'x') { f(); } if (!a === !b) { f(); } if (!!a === b) { f(); }",
        ]),

        ("typescript/reduce-without-start",
        [
            "const a = b.reduce((x, y) => x + y, 0);",
        ]),

        ("typescript/optional-chain-then-use",
        [
            "const c = (a?.b)?.c; const { d } = a?.b ?? {}; const e = { ...a?.b }; const f = a?.b.c;",
        ]),

        ("typescript/imprecise-number",
        [
            "const a = 9007199254740992; const b = 9007199254740993n; const c = 3.14159265358979323846;",
        ]),

        ("typescript/promise-executor-async",
        [
            "const p = new Promise((resolve) => { resolve(1); }); const q = Promise.all(a.map(async (x) => f(x)));",
        ]),

        ("typescript/constant-binary-result",
        [
            "if (a.length === 0) { f(); } const a = (b ?? c) ?? 2; const d = b || {};",
        ]),

        ("typescript/literal-called",
        [
            "const a = ['x', (b)]; f('x');",
        ]),

        ("typescript/statement-without-effect",
        [
            "function f(a: number) { a = 3; a && g(); g(); void g(); delete a.b; } 'use strict';",
        ]),

        ("typescript/extra-arguments",
        [
            "function f(a: number, ...b: number[]) { return a; } f(1, 2); function g(a: number) { return a; } g(1);",
        ]),

        ("typescript/unhandled-promise",
        [
            "async function f() { await g(); void g(); return g(); } async function g() { await h(); } async function k() { h(); }",
        ]),

        ("typescript/world-accessible-file",
        [
            "fs.chmodSync(file, 0o600); fs.mkdir(dir, { mode: 0o755 }, cb); fs.writeFile(file, '777', cb);",
        ]),

        ("typescript/xxe",
        [
            "libxml.parseXml(body, { noent: false }); libxml.parseXml(body);",
        ]),

        ("typescript/message-origin",
        [
            "frame.contentWindow.postMessage(data, 'https://a.example'); window.addEventListener('message', (e) => { if (e.origin !== o) { return; } run(e.data); });",
        ]),

        ("typescript/command-from-path",
        [
            "import { spawn } from 'child_process'; spawn('/usr/bin/git', ['log']); run('git');",
        ]),

        ("typescript/weak-tls-version",
        [
            "https.createServer({ minVersion: 'TLSv1.2' });",
        ]),

        ("typescript/short-key",
        [
            "crypto.generateKeyPairSync('rsa', { modulusLength: 4096 }); crypto.createECDH('secp256k1');",
        ]),

        ("typescript/csrf-disabled",
        [
            "lusca({ csrf: true }); csurf({ ignoreMethods: ['GET', 'HEAD'] });",
        ]),

        ("typescript/debug-in-production",
        [
            "import errorhandler from 'errorhandler'; if (process.env.NODE_ENV === 'development') { app.use(errorhandler()); }",
        ]),

        ("typescript/permissive-cors",
        [
            "res.setHeader('Access-Control-Allow-Origin', 'https://a.example'); app.use(cors({ origin: ['https://a.example'] })); const o = { origin: true };",
        ]),

        ("typescript/window-open-opener",
        [
            "window.open('https://a.example', '_blank', 'noopener'); window.open('/a');",
        ]),

        ("typescript/template-escaping-disabled",
        [
            "nunjucks.configure('views', { autoescape: true }); Handlebars.compile(t);",
        ]),

        ("typescript/cleartext-url",
        [
            "fetch('https://api.shop.net/orders'); fetch('http://localhost:3000/a'); const ns = 'http://www.w3.org/2000/svg'; fetch(`http://${host}/a`);",
        ]),

        ("typescript/public-writable-directory",
        [
            "fs.writeFileSync('./report.json', data); fs.readFileSync('/tmp/report.json');",
        ]),

        ("typescript/version-disclosed",
        [
            "import express from 'express'; const app = express(); app.disable('x-powered-by');",
        ]),

        ("typescript/large-request-accepted",
        [
            "import multer from 'multer'; const upload = multer({ dest: 'up/', limits: { fileSize: 1000000 } }); app.use(express.json({ limit: '1mb' }));",
        ]),

        ("typescript/security-header-disabled",
        [
            "app.use(helmet()); app.use(helmet({ hsts: { maxAge: 31536000 } })); const o = { hsts: false };",
        ]),

        ("typescript/script-without-integrity",
        [
            "const s = document.createElement('script'); s.src = 'https://cdn.a.net/x.js'; s.integrity = hash; const i = document.createElement('img'); i.src = 'https://a.net/x.png';",
        ]),

        ("typescript/session-fixation",
        [
            "app.post('/login', passport.authenticate('local'), (req, res) => { req.session.regenerate(() => res.redirect('/')); }); app.get('/a', passport.authenticate('jwt'), (req, res) => { res.send('a'); });",
        ]),

        ("typescript/template-from-input",
        [
            "import pug from 'pug'; function f(name: string) { return pug.render('h1= name', { name }); }",
        ]),

        ("typescript/static-files-with-session",
        [
            "import session from 'express-session'; app.use(express.static('public')); app.use(session({ secret: s }));",
        ]),

        ("typescript/sanitizer-bypass",
        [
            "DOMPurify.sanitize(html, { ADD_TAGS: ['video'], ADD_ATTR: ['target'] });",
        ]),

        ("typescript/hardcoded-ip",
        [
            "const host = '127.0.0.1'; const v = '1.2.3'; const any = '0.0.0.0';",
        ]),

        ("typescript/console-output",
        [
            "logger.info('a'); console.error('a');",
        ]),

        ("typescript/function-naming",
        [
            "function getTotal() { return 1; } function App() { return <div />; }",
        ]),

        ("typescript/type-naming",
        [
            "class MyClass { a = 1; } interface HTMLThing { a: string; }",
        ]),

        ("typescript/variable-naming",
        [
            "const totalPrice = 1; const MAX_PRICE = 2; const _private = 3;",
        ]),

        ("typescript/file-too-long",
        [
            "const a = 1;",
        ]),

        ("typescript/function-too-long",
        [
            "function f() { return 1; }",
        ]),

        ("typescript/collapsible-if",
        [
            "if (a) { if (b) { f(); } g(); } if (a) { if (b) { f(); } else { g(); } } if (a && b) { f(); }",
        ]),

        ("typescript/complex-condition",
        [
            "const x = a && b || c;",
        ]),

        ("typescript/unused-private-member",
        [
            "class E { private f = effect(() => g()); } class C { private a = 1; #c = 2; b() { return this.a + this.#c; } } class D { a = 1; }",
        ]),

        ("typescript/too-many-parameters",
        [
            "function f(a, b) { return 1; }",
        ]),

        ("typescript/empty-block",
        [
            "if (a) { /* on purpose */ } function f() { } try { f(); } catch { }",
        ]),

        ("typescript/shadowed-variable",
        [
            "function f() { const a = 1; return () => { const b = 2; return b; }; }",
        ]),

        ("typescript/label",
        [
            "for (const a of b) { f(a); } const o = { outer: 1 };",
        ]),

        ("typescript/assignment-in-expression",
        [
            "a = b = 3; while ((m = re.exec(s)) !== null) { f(m); } a && (b = 1); const h = () => (a = 1);",
        ]),

        ("typescript/boolean-literal-comparison",
        [
            "if (a === true) { f(); } if (a) { f(); } const c = a || false;",
        ]),

        ("typescript/return-boolean-literal",
        [
            "function f(a: number) { if (a > 1) { return true; } g(); return false; }",
        ]),

        ("typescript/unused-import",
        [
            "import { a, b as c } from './c'; import type { T } from './t'; f(a, c); const y: T = 1; import './styles';",
        ]),

        ("typescript/todo-comment",
        [
            "// All done",
        ]),

        ("typescript/unused-parameter",
        [
            "function f(a: number, b: number) { return a + b; } f(1, 2); function g(a: number, _b: number) { return a; } export function h(a: number) { return 1; } function cb(a, b) { return a; } on(cb);",
        ]),

        ("typescript/empty-function",
        [
            "function f() { /* nothing to do */ } class C { constructor(private a: number) { } }",
        ]),

        ("typescript/duplicate-string-literal",
        [
            "f('application/json'); f('application/json'); f('ab'); f('ab'); f('ab'); f('ab');",
        ]),

        ("typescript/nested-block",
        [
            "function f() { if (a) { g(); } { const b = 1; g(b); } }",
        ]),

        ("typescript/missing-braces",
        [
            "if (a) { f(); } else if (b) { g(); }",
        ]),

        ("typescript/label-in-switch",
        [
            "switch (a) { case 1: f(); break; case two: g(); break; }",
        ]),

        ("typescript/commented-out-code",
        [
            "// The total is price * count // const a = 1; gives an error; const b = 1;",
        ]),

        ("typescript/else-if-without-else",
        [
            "if (a) { f(); } else if (b) { g(); } else { h(); } if (c) { f(); }",
        ]),

        ("typescript/for-as-while",
        [
            "for (;;) { if (f()) { break; } } for (let a = 0; a < 3; a++) { f(); } for (; a < 3; a++) { f(); }",
        ]),

        ("typescript/case-fallthrough",
        [
            "switch (a) { case 1: case 2: f(); break; case 3: g(); // falls through\n case 4: h(); }",
        ]),

        ("typescript/small-switch",
        [
            "switch (a) { case 1: f(); break; case 2: g(); break; default: h(); }",
        ]),

        ("typescript/switch-without-default",
        [
            "switch (a) { case 1: f(); break; default: g(); }",
        ]),

        ("typescript/octal-literal",
        [
            """const a = 0o10; const b = 0; const c = 0.5; const d = '\x41'; const e = '\0';""",
        ]),

        ("typescript/deep-nesting",
        [
            "function f() { if (a) { if (b) { g(); } } }",
        ]),

        ("typescript/loose-equality",
        [
            "if (a === 1) { f(); } if (a == null) { f(); } if (typeof a == 'string') { f(); }",
        ]),

        ("typescript/public-static-field-writable",
        [
            "class C { static readonly a = 1; private static b = 2; c = 3; }",
        ]),

        ("typescript/call-on-next-line",
        [
            "const a = b;\n(c || d).e(); f(\na);",
        ]),

        ("typescript/too-many-switch-cases",
        [
            "switch (a) { case 1: f(); }",
        ]),

        ("typescript/unused-local",
        [
            "function f() { const a = 1; const _b = 2; return a; } const top = 1; function g() { const { c, ...rest } = o; return rest; }",
        ]),

        ("typescript/variable-returned-at-once",
        [
            "function f() { const a = g(); a.b(); return a; } function h() { const a: T = g(); return a; }",
        ]),

        ("typescript/function-in-loop",
        [
            "for (let i = 0; i < 3; i++) { setTimeout(() => f(i), 10); } for (const a of b) { on('x', () => f(a)); } for (var j = 0; j < 3; j++) { b.map((x) => x + j); }",
        ]),

        ("typescript/multiline-string",
        [
            "const a = `one\ntwo`; const b = 'one \\n two';",
        ]),

        ("typescript/array-constructor",
        [
            "const a = new Array(3); const b = [1, 2];",
        ]),

        ("typescript/wrapper-object",
        [
            "const a = Boolean(b); function f(a: string) { return a; }",
        ]),

        ("typescript/cyclomatic-complexity",
        [
            "function f(a) { return a && a.b; }",
        ]),

        ("typescript/default-parameter-not-last",
        [
            "function f(a: number, b = 1, ...c: number[]) { return a + b; }",
        ]),

        ("typescript/nested-switch",
        [
            "switch (a) { case 1: f(); } switch (b) { case 2: f(); }",
        ]),

        ("typescript/overwritten-assignment",
        [
            "function f() { let a = 0; a = g(2); a = g(a); return a; }",
        ]),

        ("typescript/duplicate-branch",
        [
            "if (a) {\nf();\ng();\n} else if (b) {\nf();\nh();\n} else if (c) { f(); } else if (d) { f(); }",
        ]),

        ("typescript/inverted-boolean-check",
        [
            "if (!(a < b)) { f(); } if (!(a && b)) { f(); } if (!(a in b)) { f(); }",
        ]),

        ("typescript/for-counter-mismatch",
        [
            "for (let i = 0; i < 10; i++) { f(i); } for (let n = first; n; n = n.next) { f(n); }",
        ]),

        ("typescript/deeply-nested-functions",
        [
            "function a() { return () => () => 1; }",
        ]),

        ("typescript/empty-class",
        [
            "class A extends B { } class C { a = 1; }",
        ]),

        ("typescript/wildcard-import",
        [
            "import { b } from './a'; b(); export { c } from './c';",
        ]),

        ("typescript/swapped-arguments",
        [
            "function area(width: number, height: number) { return width * height; } area(width, height); area(h, w);",
        ]),

        ("typescript/loop-counter-changed",
        [
            "for (let i = 0; i < 9; i++) { b = i; }",
        ]),

        ("typescript/setter-without-getter",
        [
            "class C { set a(v: number) { this.b = v; } get a() { return this.b; } } class D { @Input() set x(v: number) { this.b = v; } }",
        ]),

        ("typescript/object-constructor",
        [
            "const a = {}; const b = Object(c);",
        ]),

        ("typescript/lowercase-constructor",
        [
            "class Person { a = 1; } const p = new Person(); const q = new ctor();",
        ]),

        ("typescript/misleading-indentation",
        [
            "if (a)\n  f();\ng(); if (a) {\n  f();\n}",
        ]),

        ("typescript/arguments-callee",
        [
            "function f() { return arguments.length; }",
        ]),

        ("typescript/index-of-positive",
        [
            "if (a.indexOf('b') >= 0) { f(); } if (a.indexOf('b') > -1) { f(); }",
        ]),

        ("typescript/useless-catch",
        [
            "try { f(); } catch (e) { log(e); throw e; } try { f(); } catch (e) { throw new Error('x', { cause: e }); }",
        ]),

        ("typescript/variable-redeclared",
        [
            "function f() { var a = 1; return () => { var a = 2; return a; }; } const x = 1; for (var i = 0; i < 2; i++) { g(); } for (var i = 0; i < 3; i++) { g(); }",
        ]),

        ("typescript/delete-array-element",
        [
            "const a = {}; delete a[key]; delete a.b;",
        ]),

        ("typescript/field-could-be-readonly",
        [
            "class C { private a = 1; private readonly c = 2; b() { this.a = 2; return this.c; } d = 1; }",
        ]),

        ("typescript/non-null-assertion",
        [
            "const a = b?.c;",
        ]),

        ("typescript/global-this",
        [
            "import a from 'a'; type F = (this: C, d: string) => void; class C { b = () => this.c; } function f() { return this; }",
        ]),

        ("typescript/inferrable-type",
        [
            "const a = 1; const b: number = f(); const c: number | string = 1;",
        ]),

        ("typescript/nested-ternary",
        [
            "const a = b ? 1 : 2;",
        ]),

        ("typescript/object-shorthand",
        [
            "const o = { a, b: c, d: () => 1, e() { return 2; } };",
        ]),

        ("typescript/no-var",
        [
            "const a = 1; let b = 2; declare var c: number;",
        ]),

        ("typescript/string-concatenation",
        [
            "const a = `Hello ${b}!`; const c = 'x' + d; const e = 'a' + 'b' + 'c';",
        ]),

        ("typescript/arguments-object",
        [
            "function f(...args: number[]) { return args[0]; } function g() { return h.apply(this, arguments); }",
        ]),

        ("typescript/invariant-return",
        [
            "function f(a: number) { if (a) { return 3; } return 4; } function h(a: number) { return 3; }",
        ]),

        ("typescript/prototype-assignment",
        [
            "class A { b() { return 1; } } A.b = function () { return 1; };",
        ]),

        ("typescript/require-import",
        [
            "const b = require('b');",
        ]),

        ("typescript/redundant-jump",
        [
            "function f() { if (a) { return; } g(); }",
        ]),

        ("typescript/literal-thrown",
        [
            "throw new Error('failed'); throw error;",
        ]),

        ("typescript/void-operator",
        [
            "void f(); const a = undefined;",
        ]),

        ("typescript/inconsistent-return",
        [
            "function f(a) { if (a) { return undefined; } return a.b; } function g(a) { if (a) { return; } h(); }",
        ]),

        ("typescript/duplicate-import",
        [
            "import { a } from 'x'; import type { B } from 'x'; import { c } from 'y'; f(a, c); let d: B;",
        ]),

        ("typescript/joined-conditionals",
        [
            "if (a) {\nf();\n} else if (b) {\ng();\n}\nif (c) {\nh();\n}",
        ]),

        ("typescript/empty-interface",
        [
            "interface A { b: string; } interface C extends A, D { }",
        ]),

        ("typescript/unused-collection",
        [
            "function f() { const a = []; a.push(1); return a; }",
        ]),

        ("typescript/misleading-mutation",
        [
            "const b = [...a].reverse(); a = a.reverse(); a.sort(); const c = f().sort();",
        ]),

        ("typescript/await-on-value",
        [
            "async function f() { await Promise.all([g(), h()]); await g(); await (a ?? b); }",
        ]),

        ("typescript/overloads-apart",
        [
            "interface A { b(): void; b(x: number): void; c(): void; }",
        ]),

        ("typescript/angle-bracket-cast",
        [
            "const a = c as B; const d = f<B>(c);",
        ]),

        ("typescript/index-loop",
        [
            "for (let i = 0; i < a.length; i++) { f(a[i], i); } for (const b of a) { f(b); } for (let i = 0; i < a.length; i++) { a[i] = 1; }",
        ]),

        ("typescript/for-in-on-array",
        [
            "const a = [1, 2]; for (const b of a) { f(b); } for (const k in o) { f(k); }",
        ]),

        ("typescript/sparse-array",
        [
            "const a = [1, 2,]; const [, b] = c;",
        ]),

        ("typescript/identical-functions",
        [
            "function a(x) {\nf(x);\ng(x);\n}\nfunction b(x) {\nf(x);\nh(x);\n}",
        ]),

        ("typescript/module-keyword",
        [
            "namespace A { export const b = 1; } declare module 'x' { const y: number; }",
        ]),

        ("typescript/this-alias",
        [
            "function f() { const { a } = this; g(() => this.b); }",
        ]),

        ("typescript/await-returned",
        [
            "async function f() { return g(); } async function h() { try { return await g(); } catch { return 1; } }",
        ]),

        ("typescript/default-case-in-the-middle",
        [
            "switch (a) { case 1: f(); break; case 2: h(); break; default: g(); }",
        ]),

        ("typescript/in-on-array",
        [
            "if (['x', 'y'].includes(a)) { f(); } if (a in o) { f(); }",
        ]),

        ("typescript/duplicate-type-constituent",
        [
            "type A = string | number; type B = string | undefined;",
        ]),

        ("typescript/long-union",
        [
            "type A = 1 | 2 | 3 | 4; function f(a: 1 | 2) { return a; }",
        ]),

        ("typescript/undefined-argument",
        [
            "function f(a: number, b: number | undefined) { return a; } f(1, undefined); set(undefined);",
        ]),

        ("typescript/nested-template",
        [
            "const a = `x ${b}`; const c = `x ${d.map((e) => `y ${e}`).join('')}`; const f = `x ${g ? `y ${h}` : ''}`;",
        ]),

        ("typescript/promise-constructor-wrapper",
        [
            "const p = Promise.resolve(1); const q = new Promise((resolve) => setTimeout(resolve, 10));",
        ]),

        ("typescript/optional-undefined",
        [
            "interface A { b?: string; c: string | undefined; d?: string | null; }",
        ]),

        ("typescript/regexp-constructor",
        [
            "const a = /a+/; const b = new RegExp(c); const d = new RegExp('a/b');",
        ]),

        ("typescript/redundant-boolean-cast",
        [
            "const b = !!a; if (a) { f(); }",
        ]),

        ("typescript/computed-enum-member",
        [
            "enum A { B = 1, C = 1 << 2, D = 'x' }",
        ]),

        ("typescript/starts-with",
        [
            "if (a.startsWith('b')) { f(); } if (/^a+/.test(a)) { f(); }",
        ]),

        ("typescript/redundant-type-alias",
        [
            "type Id = string & { __brand: 'id' }; type A = B | C; export type Name = string;",
        ]),

        ("typescript/this-return-type",
        [
            "class A { b(): this { return this; } d(): A { return new A(); } }",
        ]),

        ("typescript/misleading-non-null",
        [
            "if (a !== b) { f(); } const c = a!.b;",
        ]),

        ("typescript/pointless-type-constraint",
        [
            "function f<T extends object>(a: T) { return a; }",
        ]),

        ("typescript/mixed-enum",
        [
            "enum A { B = 1, C, D } enum E { F = 'f', G = 'g' } enum H { I, J }",
        ]),

        ("typescript/duplicate-enum-value",
        [
            "enum A { B = 1, C = 2 }",
        ]),

        ("typescript/optional-chain",
        [
            "if (a?.b) { f(); } if (a && b.c) { f(); } const c = a && a.b;",
        ]),

        ("typescript/as-const",
        [
            "const a = 'x' as const; const b = c as 'x';",
        ]),

        ("typescript/match-instead-of-exec",
        [
            "const a = /c/.exec(b); const d = b.match(/c/g);",
        ]),

        ("typescript/function-type",
        [
            "type F = (a: string) => void; interface G { (a: string): void; b: number; }",
        ]),

        ("typescript/nullish-coalescing",
        [
            "const a = b ?? c; const d = b != null ? b.e : c;",
        ]),

        ("typescript/constructor-returns-value",
        [
            "class A { constructor() { if (c) { return; } this.b = 1; } }",
        ]),

        ("typescript/useless-bind",
        [
            "const a = (function () { return this.b; }).bind(this); const c = d.bind(this);",
        ]),

        ("typescript/native-prototype-extended",
        [
            "function Set() { } Set.prototype.last = function () { return 1; }; MyList.prototype.last = function () { return 1; };",
        ]),

        ("typescript/needless-ternary",
        [
            "const a = b ? 1 : 2; const d = b ? b.c : e;",
        ]),

        ("typescript/undefined-initializer",
        [
            "let a; const b = undefined; let c = null;",
        ]),

        ("typescript/useless-constructor",
        [
            "class A { constructor(private b: number) { } } class C extends D { constructor() { super(1); } }",
        ]),

        ("typescript/useless-rename",
        [
            "import { a as c } from 'b'; f(c); const { d: e } = g;",
        ]),

        ("typescript/has-own",
        [
            "if (Object.hasOwn(a, b)) { f(); }",
        ]),

        ("typescript/proto-property",
        [
            "const a = Object.getPrototypeOf(b);",
        ]),

        ("typescript/lonely-if",
        [
            "if (a) { f(); } else if (b) { g(); } if (a) { f(); } else { if (b) { g(); } h(); }",
        ]),

        ("typescript/object-spread",
        [
            "const a = { ...b }; Object.assign(c, b);",
        ]),

        ("typescript/spread-instead-of-apply",
        [
            "Math.max(...a); f.apply(this, a);",
        ]),

        ("typescript/literal-rejected",
        [
            "const p = Promise.reject(new Error('no')); reject('x');",
        ]),

        ("typescript/useless-call",
        [
            "f.call(a, b); a.b.call(c, d);",
        ]),

        ("typescript/self-comparison-for-nan",
        [
            "if (Number.isNaN(a)) { f(); } if (a !== b) { f(); }",
        ]),

        ("typescript/declaration-in-case",
        [
            "switch (a) { case 1: { const b = 2; f(b); break; } }",
        ]),

        ("typescript/absolute-import",
        [
            "import a from './a'; f(a);",
        ]),

        ("typescript/mutable-export",
        [
            "export const a = 1; let b = 2;",
        ]),

        ("typescript/async-in-constructor",
        [
            "class A { async load() { this.b = await f(); } constructor() { this.b = 1; } }",
        ]),

        ("typescript/async-without-await",
        [
            "async function f() { return await g(); } async function h() { }",
        ]),

        ("typescript/comma-operator",
        [
            "for (let i = 0, j = 1; i < j; i++, j--) { f(); } f(a, b);",
        ]),

        ("typescript/increment-in-expression",
        [
            "a++; for (let i = 0; i < 3; i++) { g(); }",
        ]),

        ("typescript/inequality-in-for",
        [
            "for (let i = 0; i < 10; i += 3) { f(i); } for (let n = a; n !== null; n = n.next) { f(n); }",
        ]),

        ("typescript/nested-promise",
        [
            "f().then((a) => g(a)).then((b) => h(b)); f().then((a) => g(a).then((b) => h(a, b)));",
        ]),

        ("typescript/await-in-loop",
        [
            "async function f() { await Promise.all(b.map((a) => g(a))); for await (const c of d) { h(c); } }",
        ]),

        ("typescript/lodash-default-import",
        [
            "import map from 'lodash/map'; map(a);",
        ]),

        ("typescript/memoize-key",
        [
            "import { memoize } from 'lodash'; const f = memoize((a) => a + 1); const g = memoize((a, b) => a + b, (a, b) => `${a}-${b}`);",
        ]),

        ("typescript/cognitive-complexity",
        [
            "function f(a) { if (a) { g(); } else if (a.b) { h(); } else { i(); } return a && b && c; }",
        ]),

        ("typescript/exclusive-test",
        [
            "it('a', () => { expect(f()).toBe(1); });",
        ]),

        ("typescript/skipped-test",
        [
            "// Waits for the new API\nit.skip('a', () => { expect(f()).toBe(1); });\nit('b', () => { expect(f()).toBe(1); });",
        ]),

        ("typescript/assertion-on-itself",
        [
            "it('a', () => { expect(b).toBe(c); expect(f()).toBe(f()); });",
        ]),

        ("typescript/constant-assertion",
        [
            "it('a', () => { expect(f()).toBe(true); expect('a').toBe(f()); });",
        ]),

        ("typescript/test-without-assertion",
        [
            "it('a', () => { expect(f()).toBe(1); }); it('b', () => { assertValid(f()); });",
        ]),

        ("typescript/incomplete-assertion",
        [
            "it('a', () => { expect(f()).toBeTruthy(); expect(b).to.be.true; });",
        ]),

        ("typescript/sleep-in-test",
        [
            "it('a', () => { cy.wait('@users'); expect(b).toBe(1); });",
        ]),

        ("typescript/test-file-without-tests",
        [
            "describe('a', () => { it('b', () => { expect(f()).toBe(1); }); }); describe('c', () => { sharedTests(); });",
        ]),

        ("typescript/swapped-assertion-arguments",
        [
            "it('a', () => { assert.equal(f(), 1); expect(f()).toBe(1); });",
        ]),

        ("typescript/specific-assertion",
        [
            "it('a', () => { expect(b).toHaveLength(1); expect(b).toBe(c); expect(d.ok).toBe(true); });",
        ]),

        ("typescript/any-error-expected",
        [
            "it('a', () => { expect(() => f()).toThrow('bad'); expect(() => g()).not.toThrow(); });",
        ]),

        ("typescript/test-retries",
        [
            "this.retries(0); jest.setTimeout(1000);",
        ]),

        ("typescript/code-after-done",
        [
            "it('a', (done) => { f(() => { expect(b).toBe(1); done(); }); });",
        ]),

        ("typescript/duplicate-test-title",
        [
            "it('a', () => { expect(f()).toBe(1); }); it('b', () => { expect(g()).toBe(1); });",
        ]),

        ("typescript/empty-test-title",
        [
            "it('adds', () => { expect(f()).toBe(1); });",
        ]),

        ("typescript/hook-after-tests",
        [
            "describe('s', () => { beforeEach(() => { g(); }); it('a', () => { expect(f()).toBe(1); }); });",
        ]),

        ("typescript/assertion-outside-test",
        [
            "describe('s', () => { it('a', () => { expect(g()).toBe(1); }); });",
        ]),

        ("typescript/async-suite",
        [
            "describe('s', () => { it('a', async () => { expect(await f()).toBe(1); }); });",
        ]),

        ("typescript/unawaited-assertion",
        [
            "it('a', async () => { await expect(f()).resolves.toBe(1); }); it('b', () => expect(f()).rejects.toThrow());",
        ]),

        ("typescript/debug-command-in-test",
        [
            "screen.getByRole('button'); logger.debug('a');",
        ]),

        ("typescript/done-and-promise",
        [
            "it('a', async () => { await f(); expect(g()).toBe(1); }); it('b', (done) => { f(done); });",
        ]),

        ("typescript/interpolated-snapshot",
        [
            "it('a', () => { expect(b).toMatchInlineSnapshot(`x`); });",
        ]),

        ("typescript/empty-test-data",
        [
            "it.each([1, 2])('a %s', (b) => { expect(b).toBe(1); });",
        ]),

        ("typescript/throwing-assertion-without-function",
        [
            "it('a', async () => { expect(() => f()).toThrow(); await expect(f()).rejects.toThrow(); });",
        ]),

        ("typescript/duplicate-test-case",
        [
            "it.each([[1, 2], [2, 1]])('a %s', (b) => { expect(b).toBe(1); });",
        ]),

        ("typescript/mock-inside-function",
        [
            "vi.mock('./b'); it('a', () => { vi.doMock('./c'); expect(f()).toBe(1); });",
        ]),

        ("typescript/network-idle-wait",
        [
            "await page.waitForLoadState('load');",
        ]),

        ("typescript/forced-interaction",
        [
            "await page.click('#a'); fs.rm(p, { force: true });",
        ]),

        ("typescript/combined-assertion",
        [
            "it('a', () => { expect(b).toBe(true); expect(c).toBe(true); });",
        ]),

        ("typescript/act-around-testing-library",
        [
            "act(() => { vi.advanceTimersByTime(10); }); render(b);",
        ]),

        ("typescript/global-regex-in-query",
        [
            "screen.getByText(/save/i); text.replace(/a/g, 'b');",
        ]),

        ("typescript/side-effect-in-wait-for",
        [
            "fireEvent.click(b); await waitFor(() => { expect(c).toBe(1); });",
        ]),

        ("typescript/promise-to-fire-event",
        [
            "fireEvent.click(await screen.findByRole('button')); fireEvent.click(screen.getByRole('button'));",
        ]),

        ("typescript/unawaited-query",
        [
            "import { screen } from '@testing-library/react'; it('a', async () => { await screen.findByText('b'); screen.getByText('c'); });",
        ]),

        ("typescript/awaited-synchronous-query",
        [
            "await screen.findByText('a'); screen.getByText('a');",
        ]),

        ("typescript/wait-for-removed-getter",
        [
            "await waitFor(() => expect(screen.queryByText('a')).not.toBeInTheDocument()); expect(screen.getByText('b')).toBeInTheDocument(); expect(screen.getByText('b')).not.toBeNull();",
        ]),

        ("typescript/get-by-in-wait-for",
        [
            "await screen.findByText('a'); await waitFor(() => expect(f).toHaveBeenCalled());",
        ]),

        ("typescript/cypress-non-retryable",
        [
            "cy.get('a').should('have.length', 1); cy.get('a').then((b) => { f(b); });",
        ]),

        ("typescript/render-without-result",
        [
            "class A extends React.Component { render() { return null; } } class B { render() { f(); } }",
        ]),

        ("typescript/comment-in-jsx-text",
        [
            "function A() { return <div>{/* hidden */}a // b</div>; }",
        ]),

        ("typescript/number-rendered-by-condition",
        [
            "function A() { return <div>{b.length > 0 && <B />}</div>; }",
        ]),

        ("typescript/conditional-hook",
        [
            "import { useState } from 'react'; function A({ b }) { const [c] = useState(1); if (b) { return null; } return c; }",
        ]),

        ("typescript/state-set-while-rendering",
        [
            "import { useState } from 'react'; function A() { const [b, setB] = useState(1); useEffect(() => { setB(2); }, []); return b; }",
        ]),

        ("typescript/state-set-to-itself",
        [
            "import { useState } from 'react'; function A() { const [b, setB] = useState(1); return (c) => setB(b + 1); } function C() { const [d, setD] = useState(1); return () => { const d = f(); setD(d); }; }",
        ]),

        ("typescript/missing-key",
        [
            "function A() { return <ul>{b.map((c) => <li key={c}>{c}</li>)}</ul>; }",
        ]),

        ("typescript/nested-component",
        [
            "const B = () => <b />; function A() { return <B />; }",
        ]),

        ("typescript/index-as-key",
        [
            "function A() { return <ul>{b.map((c, i) => <li key={c.id}>{i}</li>)}</ul>; }",
        ]),

        ("typescript/function-in-jsx-prop",
        [
            "function A() { return <b onClick={() => f()} />; }",
        ]),

        ("typescript/unstable-context-value",
        [
            "function A() { const v = useMemo(() => ({ b: 1 }), []); return <C.Provider value={v}><B /></C.Provider>; }",
        ]),

        ("typescript/state-mutated",
        [
            "import React from 'react'; class A extends React.Component { constructor() { super(); this.state = { c: 1 }; } b() { this.setState({ c: 2 }); } }",
        ]),

        ("typescript/unknown-jsx-attribute",
        [
            """import React from 'react'; function A() { return <div className="a"><my-tag class="c" /></div>; }""",
        ]),

        ("typescript/children-prop",
        [
            "function A() { return <B>{c}</B>; }",
        ]),

        ("typescript/useless-fragment",
        [
            "function A() { return <><B /><C /></>; }",
        ]),

        ("typescript/render-result-used",
        [
            "ReactDOM.render(b, c);",
        ]),

        ("typescript/state-naming",
        [
            "const [a, setA] = useState(1); const [, setB] = useState(2);",
        ]),

        ("typescript/state-from-previous-state",
        [
            "class A extends React.Component { b() { this.setState((s) => ({ c: s.c + 1 })); this.setState({ c: 1 }); } }",
        ]),

        ("typescript/this-in-function-component",
        [
            "function A(props) { return <b c={props.d} />; } class B extends React.Component { render() { return <b c={this.props.d} />; } }",
        ]),

        ("typescript/writable-props",
        [
            "function A({ b }: Readonly<{ b: string }>) { return <c d={b} />; }",
        ]),

        ("typescript/children-with-inner-html",
        [
            "function A() { return <div dangerouslySetInnerHTML={{ __html: B }} />; }",
        ]),

        ("typescript/should-update-in-pure-component",
        [
            "class A extends React.Component { shouldComponentUpdate() { return b; } }",
        ]),

        ("typescript/component-naming",
        [
            "function A() { return <MyWidget />; }",
        ]),

        ("typescript/old-react-api",
        [
            "class A extends React.Component { componentDidMount() { this.b = 1; } } function B() { return <b ref={c} />; }",
        ]),

        ("typescript/debounce-while-rendering",
        [
            "import debounce from 'lodash/debounce'; function A() { const b = useMemo(() => debounce(c, 10), []); return <d onClick={b} />; }",
        ]),

        ("typescript/empty-lifecycle-method",
        [
            "@Component({}) class A { ngOnInit() { this.b = 1; } } class C { ngOnInit() { } }",
        ]),

        ("typescript/missing-lifecycle-interface",
        [
            "@Component({}) class A implements OnInit { ngOnInit() { this.b = 1; } }",
        ]),

        ("typescript/not-standalone",
        [
            "@Component({ standalone: true }) class A { b = 1; }",
        ]),

        ("typescript/aliased-binding",
        [
            "@Component({}) class A { @Input() b = 1; } @Directive({ selector: '[appB]' }) class D { @Input('appB') c = 1; }",
        ]),

        ("typescript/bindings-in-metadata",
        [
            "@Component({ selector: 'a' }) class A { @Input() a = 1; } @Component({ hostDirectives: [{ directive: D, inputs: ['x'] }] }) class B { b = 1; }",
        ]),

        ("typescript/output-naming",
        [
            "@Component({}) class A { @Output() saved = new EventEmitter(); closed = output(); }",
        ]),

        ("typescript/pipe-without-interface",
        [
            "@Pipe({ name: 'a' }) class A implements PipeTransform { transform(b: string) { return b; } }",
        ]),

        ("typescript/invalid-regex",
        [
            "const a = new RegExp('(b)');",
        ]),

        ("typescript/empty-regex-class",
        [
            "const a = /b[c]/; const d = /[^]/;",
        ]),

        ("typescript/regex-matches-nothing-repeated",
        [
            "const a = /(?:b+c?)*/;",
        ]),

        ("typescript/complex-regex",
        [
            """const a = /^\d+$/;""",
        ]),

        ("typescript/mixed-regex-anchors",
        [
            """const a = /^(?:b|c)$/; const d = /^b|^c/; const e = /^\s+|\s+$/g;""",
        ]),

        ("typescript/unused-regex-group-name",
        [
            """const m = /(?<year>\d+)/.exec(a); f(m.groups.year);""",
        ]),

        ("typescript/unicode-regex-without-flag",
        [
            """const a = /\p{L}+/u; const b = /p{2}/;""",
        ]),

        ("typescript/combined-character-in-class",
        [
            "const a = /(?:👍🏽)/u; const b = /[é]/;",
        ]),

        ("typescript/duplicate-in-regex-class",
        [
            "const a = /[a-z_]/;",
        ]),

        ("typescript/useless-lazy-quantifier",
        [
            "const a = /b.*?c/;",
        ]),

        ("typescript/regex-single-character-alternatives",
        [
            "const a = /[bcd]/; const e = /(?:bc|d)/;",
        ]),

        ("typescript/empty-regex-alternative",
        [
            "const a = /(?:b|c)/;",
        ]),

        ("typescript/control-character-in-regex",
        [
            """const a = /b\tc\n/;""",
        ]),

        ("typescript/repeated-spaces-in-regex",
        [
            "const a = /b {3}c/;",
        ]),

        ("typescript/replacement-group-missing",
        [
            "a.replace(/(b)c/, '$1'); a.replace(/b/, '$&'); a.replace(/b/, '$$1');",
        ]),

        ("typescript/empty-regex-group",
        [
            """const a = /b\(\)/;""",
        ]),

        ("typescript/global-regex-state",
        [
            "const re = /b/; if (re.test(a)) { f(); } const all = /c/g; while ((m = all.exec(a))) { f(m); }",
        ]),

        ("typescript/verbose-regex",
        [
            """const a = /\d+/; const b = /[0-9a-f]/;""",
        ]),

        ("typescript/regex-single-character-class",
        [
            "const a = /bc/; const d = /[.]/; const e = /[^b]/;",
        ]),

        ("typescript/useless-escape",
        [
            """const a = 'b\\d\n'; const c = /\d\/\-/; const d = '\'';""",
        ]),

        ("typescript/click-without-key",
        [
            """function A() { return <button onClick={f}>b</button>; } function B() { return <div role="button" tabIndex={0} onClick={f} onKeyDown={g}>b</div>; } function C() { return <D onClick={f} />; }""",
        ]),

        ("typescript/table-without-headers",
        [
            """function A() { return <table><tr><th>c</th></tr><tr><td>b</td></tr></table>; } function B() { return <table role="presentation"><tr><td>b</td></tr></table>; }""",
        ]),

        ("typescript/button-without-type",
        [
            """function A() { return <form><button type="submit">b</button></form>; } function B() { return <button onClick={f}>b</button>; }""",
        ]),

        ("typescript/missing-alt",
        [
            """function A() { return <img src={b} alt="" />; } function B() { return <img {...c} />; }""",
        ]),

        ("typescript/missing-frame-title",
        [
            """function A() { return <iframe src={b} title="Map" />; }""",
        ]),

        ("typescript/media-without-captions",
        [
            """function A() { return <video src={b}><track kind="captions" src={c} /></video>; } function B() { return <video muted src={b} />; }""",
        ]),

        ("typescript/missing-lang",
        [
            """function A() { return <html lang="en"><body /></html>; }""",
        ]),

        ("typescript/object-without-content",
        [
            "function A() { return <object data={b}>c</object>; }",
        ]),

        ("typescript/invalid-aria-value",
        [
            """function A() { return <div aria-hidden="true" aria-label="x" aria-expanded={c}>b</div>; }""",
        ]),

        ("typescript/missing-aria-property",
        [
            """function A() { return <div role="checkbox" aria-checked={c} tabIndex={0}>b</div>; }""",
        ]),

        ("typescript/unsupported-aria-property",
        [
            """function A() { return <div role="option" aria-selected="true">b</div>; } function B() { return <button aria-pressed={c}>b</button>; }""",
        ]),

        ("typescript/prefer-native-element",
        [
            """function A() { return <div role="tablist">b</div>; }""",
        ]),

        ("typescript/invalid-aria-role",
        [
            """function A() { return <div role="tab">b</div>; } function B() { return <C role="admin" />; }""",
        ]),

        ("typescript/redundant-role",
        [
            """function A() { return <button role="tab">b</button>; } function B() { return <ul role="list" />; }""",
        ]),

        ("typescript/aria-activedescendant-not-focusable",
        [
            "function A() { return <div tabIndex={0} aria-activedescendant={b}>c</div>; } function B() { return <input aria-activedescendant={b} />; }",
        ]),

        ("typescript/aria-hidden-focusable",
        [
            """function A() { return <button aria-hidden="true" tabIndex={-1}>b</button>; } function B() { return <i aria-hidden="true" />; }""",
        ]),

        ("typescript/missing-link-name",
        [
            "function A() { return <a href={b}>c</a>; } function B() { return <a href={b}><C /></a>; } function D() { return <a {...e} />; }",
        ]),

        ("typescript/invalid-autocomplete",
        [
            """function A() { return <input autoComplete="email" />; }""",
        ]),

        ("typescript/positive-tabindex",
        [
            """function A() { return <div tabIndex={0} role="button">b</div>; }""",
        ]),

        ("typescript/interactive-role-on-structure",
        [
            """function A() { return <h2 role="presentation">b</h2>; } function B() { return <button role="tab">b</button>; }""",
        ]),

        ("typescript/link-as-button",
        [
            """function A() { return <a href="/c" onClick={f}>b</a>; } function B() { return <a href="#top">b</a>; }""",
        ]),

        ("typescript/tabindex-on-static-element",
        [
            """function A() { return <div tabIndex={0} role="button">b</div>; } function B() { return <div tabIndex={-1}>b</div>; }""",
        ]),

        ("typescript/access-key",
        [
            "function A() { return <button>b</button>; }",
        ]),

        ("typescript/empty-heading",
        [
            "function A() { return <h2>{b}</h2>; }",
        ]),

        ("typescript/redundant-alt",
        [
            """function A() { return <img src={b} alt="A cat" />; }""",
        ]),

        ("typescript/role-without-focus",
        [
            """function A() { return <div role="button" tabIndex={0} onClick={f} onKeyDown={g}>b</div>; }""",
        ]),

        ("typescript/label-without-control",
        [
            """function A() { return <label htmlFor="c">b</label>; } function B() { return <label>b <input /></label>; } function D() { return <label>{children}</label>; }""",
        ]),

        ("typescript/autofocus",
        [
            "function A() { return <input />; } function B() { return <dialog><input autoFocus /></dialog>; }",
        ]),

        ("typescript/scope-on-cell",
        [
            """function A() { return <th scope="col">b</th>; }""",
        ]),

        ("typescript/constant-reassigned",
        [
            "const a = 1; let b = a; b = 2; function f(c) { c = 1; } const c = 3;",
        ]),

        ("typescript/loop-with-several-jumps",
        [
            "for (const a of b) { if (a) { continue; } d(a); }",
        ]),

        ("typescript/magic-number",
        [
            "const Limit = 37; function f(a) { return a * Limit + 1; }",
        ]),

        ("typescript/undefined-assigned",
        [
            "let a = null; let b;",
        ]),

        ("typescript/flag-parameter",
        [
            "function f(a: boolean) { if (a) { b(); } c(); }",
        ]),

        ("typescript/prefer-destructuring",
        [
            "const { a } = b; const c = b.d;",
        ]),

        ("typescript/repeated-union-type",
        [
            "type T = string | number | Date; let a: T; let b: T; let c: string | null; let d: string | null; let e: string | null;",
        ]),

        ("typescript/optional-boolean-parameter",
        [
            "function f(a = false, c?: string) { b(a, c); }",
        ]),

        ("typescript/unused-prop",
        [
            "interface Props { a: string; b: string } function C({ a, b }: Props) { return <p>{a}{b}</p>; }",
        ]),

        ("typescript/jsx-lost-space",
        [
            "function f() { return <p>\n  Read the{' '}\n  <a href=\"/b\">manual</a>\n</p>; }",
        ]),

        ("typescript/roundabout-date-copy",
        [
            "const a = new Date(b); const c = new Date(b.getTime() + 1);",
        ]),

        ("typescript/mixed-spread-types",
        [
            "const a = [...(b ? [c] : [])];",
        ]),

        ("typescript/needlessly-nested-function",
        [
            "function f(a) { function g(b) { return b + a; } return g(1); }",
            "const f = a => { const { c, d: [e] } = a; function g(b) { return b + e; } return g(c); };",
        ]),

        ("typescript/error-without-message",
        [
            "function f() { throw new Error('No file'); } const s = new Error().stack;",
        ]),

        ("typescript/builtin-without-new",
        [
            "const a = new Date(); const b = new Map(); const c = String(a);",
        ]),

        ("typescript/blanket-eslint-disable",
        [
            "// eslint-disable-next-line no-console\nf();",
        ]),

        ("typescript/anonymous-default-export",
        [
            "export default function f() { a(); }",
        ]),

        ("typescript/for-each-call",
        [
            "for (const b of a) { c(b); }",
        ]),

        ("typescript/this-argument",
        [
            "a.map(b => b + this.c);",
        ]),

        ("typescript/member-of-await",
        [
            "async function f() { const { data } = await g(); return data; }",
        ]),

        ("typescript/instanceof-builtin",
        [
            "if (Array.isArray(a) || a instanceof Date) { b(); }",
        ]),

        ("typescript/roundabout-default-import",
        [
            "import a from 'b'; export { default as c } from 'd';",
        ]),

        ("typescript/negated-condition",
        [
            "if (a) { c(); } else { b(); } if (!a) { b(); }",
        ]),

        ("typescript/object-as-default",
        [
            "function f({ b = 1 } = {}) { c(b); } function g(a = {}) { c(a); }",
        ]),

        ("typescript/promise-of-one",
        [
            "async function f() { await Promise.all([a(), b()]); await Promise.all([...c]); }",
        ]),

        ("typescript/typeof-undefined",
        [
            "if (typeof window === 'undefined') { c(); } if (a.b === undefined) { c(); }",
        ]),

        ("typescript/empty-spread-fallback",
        [
            "const a = { ...b }; const c = [...(b || [])]; const d = { ...(b || { e: 1 }) };",
        ]),

        ("typescript/redundant-length-check",
        [
            "if (a.length > 0 && a.every(b)) { c(); } if (a.some(b)) { c(); }",
        ]),

        ("typescript/promise-in-async",
        [
            "async function f() { return 1; } function g() { return Promise.resolve(1); }",
        ]),

        ("typescript/useless-spread",
        [
            "const a = [...b, 3]; const c = new Set([...b, 4]); const d = [...b];",
        ]),

        ("typescript/number-without-separators",
        [
            "const a = 10_000_000; const b = 1000;",
        ]),

        ("typescript/filter-first",
        [
            "const a = b.find(c => c.d); const e = b.filter(c => c.d)[1];",
        ]),

        ("typescript/roundabout-flat",
        [
            "const a = b.flat(); const c = [].concat(b, d);",
        ]),

        ("typescript/map-then-flat",
        [
            "const a = b.flatMap(c => c.d); const e = b.map(c => c.d).flat(2);",
        ]),

        ("typescript/find-index-of-value",
        [
            "const a = b.indexOf(d); const e = b.findIndex(c => c.f === d);",
        ]),

        ("typescript/search-for-existence",
        [
            "if (a.some(b => b.c)) { d(); } if (a.filter(b => b.c).length > 3) { d(); }",
        ]),

        ("typescript/index-from-end",
        [
            "const a = b.at(-1); b[b.length - 1] = c;",
        ]),

        ("typescript/file-reader",
        [
            "const t = await a.text(); const r = new FileReader(); r.readAsDataURL(a);",
        ]),

        ("typescript/constant-set-in-constructor",
        [
            "class A { b = 0; constructor(c) { this.d = c; } }",
        ]),

        ("typescript/char-code",
        [
            "const a = b.codePointAt(0);",
        ]),

        ("typescript/roundabout-now",
        [
            "const a = Date.now(); const b = new Date().getFullYear();",
        ]),

        ("typescript/default-set-in-body",
        [
            "function f(a = 'b') { c(a); } function g(a: string | null) { a = a ?? 'b'; c(a); }",
        ]),

        ("typescript/data-attribute-access",
        [
            "const a = b.dataset.id; const c = b.getAttribute('href');",
        ]),

        ("typescript/remove-child",
        [
            "a.remove(); b.removeChild(a);",
        ]),

        ("typescript/import-then-export",
        [
            "export { a } from 'b'; import { c } from 'd'; c(); export { c };",
        ]),

        ("typescript/window-global",
        [
            "globalThis.a = 1;",
        ]),

        ("typescript/index-of-for-existence",
        [
            "if (a.includes(b)) { c(); } if (a.indexOf(b) === 0) { c(); }",
        ]),

        ("typescript/ternary-as-min-max",
        [
            "const a = Math.max(b, c); const d = b > c ? b : 0;",
        ]),

        ("typescript/bitwise-truncation",
        [
            "const a = Math.trunc(b); const c = b | 4;",
        ]),

        ("typescript/legacy-dom-insertion",
        [
            "c.before(b); a.append(b);",
        ]),

        ("typescript/roundabout-math",
        [
            "const a = Math.hypot(b, c); const d = Math.sqrt(b * b + c);",
        ]),

        ("typescript/wrapped-conversion",
        [
            "const a = b.filter(Boolean); const d = b.map(c => parseInt(c));",
        ]),

        ("typescript/length-minus-index",
        [
            "const a = b.slice(-2); const c = b.slice(d.length - 2);",
        ]),

        ("typescript/node-protocol",
        [
            "import fs from 'node:fs'; import a from './path';",
        ]),

        ("typescript/global-number-check",
        [
            "if (Number.isNaN(a)) { b(); }",
        ]),

        ("typescript/borrowed-method",
        [
            "const a = Array.prototype.slice.call(b); const c = Array.from(b);",
        ]),

        ("typescript/match-as-test",
        [
            "if (/b/.test(a)) { c(); } const d = a.match(/b/);",
        ]),

        ("typescript/array-as-set",
        [
            "const a = [1, 2, 3, 4, 5]; if (a.includes(b)) { c(a[0]); }",
        ]),

        ("typescript/set-copied-for-size",
        [
            "const a = new Set(b).size; const c = [...b].length;",
        ]),

        ("typescript/repeated-push",
        [
            "a.push(1, 2); b.push(3);",
        ]),

        ("typescript/escaped-backslashes",
        [
            """const a = String.raw`c:\b\c`; const d = '\\';""",
        ]),

        ("typescript/global-replace",
        [
            """const a = b.replaceAll('-', ''); const c = b.replace(/\d/g, ''); const d = b.replace(/-/, '');""",
        ]),

        ("typescript/trim-left-right",
        [
            "const a = b.trimStart();",
        ]),

        ("typescript/clone-through-json",
        [
            "const a = structuredClone(b); const c = JSON.parse(d);",
        ]),

        ("typescript/generic-error-for-type",
        [
            "function f(a) { if (typeof a !== 'string') { throw new TypeError('No text'); } if (!a) { throw new Error('b'); } }",
        ]),

        ("typescript/empty-import",
        [
            "import 'a'; import { b } from 'c'; export {};",
        ]),

        ("typescript/lodash-for-native",
        [
            "const a = b.map(c); const d = _.debounce(e, 100);",
        ]),

        ("typescript/shallow-clone-mutated",
        [
            "const a = _.cloneDeep(b); a.c.d = 1; const e = { ...b }; e.f = 2; const g = { ...b, c: {} }; g.c.d = 1;",
        ]),

        ("typescript/jquery-for-native",
        [
            "const a = b.trim(); $('a').hide(); $.ajax(c);",
        ]),

        ("typescript/axios-for-native",
        [
            "Promise.all([a, b]); axios.get(c);",
        ]),

        ("typescript/test-timeout-disabled",
        [
            "it('a', function () { this.timeout(5000); expect(b()).toBe(1); });",
        ]),

        ("typescript/ambiguous-link",
        [
            """function f() { return <p><a href="/b">More on b</a><a href="/c">More on c</a></p>; }""",
        ]),

        ("typescript/hardcoded-wallet-phrase",
        [
            "const mnemonic = process.env.MNEMONIC; const text = 'one two three four five six seven eight nine ten eleven twelve';",
        ]),
    ];
}
