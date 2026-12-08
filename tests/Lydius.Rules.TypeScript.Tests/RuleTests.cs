using Lydius.Analyzers.TypeScript;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;

namespace Lydius.Rules.TypeScript.Tests;

/// <summary>
/// Each rule on small TypeScript snippets (TSX when they contain JSX). Credential-shaped snippets contain <c>@@</c>,
/// removed before analysis, so neither the secrets analyzer nor the C# rules flag this file when Lydius scans its own
/// repository.
/// </summary>
public sealed class RuleTests
{
    public static TheoryData<string, string> Positives => new()
    {
        // Code injection
        { "typescript/code-injection", "function f(input: string) { return eval(input); }" },
        { "typescript/code-injection", "function f(body: string) { return new Function('a', body); }" },
        { "typescript/code-injection", """function f(name: string) { setTimeout("run('" + name + "')", 10); }""" },
        { "typescript/code-injection", "import vm from 'node:vm'; function f(code: string) { vm.runInNewContext(code, {}); }" },
        { "typescript/code-injection", "const vm = require('vm'); function f(code: string) { return new vm.Script(code); }" },
        { "typescript/code-injection", "function f(x: string) { window.eval(x); }" },

        // Command injection
        { "typescript/command-injection", "import { exec } from 'child_process'; function f(host: string) { exec('ping -c 1 ' + host); }" },
        { "typescript/command-injection", "const cp = require('child_process'); function f(file: string) { cp.execSync(`cat ${file}`); }" },
        { "typescript/command-injection", "import * as cp from 'node:child_process'; function f(dir: string) { const cmd = 'ls ' + dir; cp.exec(cmd); }" },
        { "typescript/command-injection", "import { spawn } from 'child_process'; function f(f: string) { spawn(`tar -xf ${f}`, { shell: true }); }" },
        { "typescript/command-injection", "const { exec: run } = require('child_process'); function f(b: string) { run(`git checkout ${b}`); }" },
        { "typescript/command-injection", "import shell from 'shelljs'; function f(d: string) { shell.exec('rm -rf ' + d); }" },
        { "typescript/command-injection", "import cp from 'child_process'; function f(d: string) { let cmd = 'ls'; cmd += ' ' + d; cp.exec(cmd); }" },

        // Cross-site scripting
        { "typescript/xss", "function f(el: HTMLElement, name: string) { el.innerHTML = `<b>${name}</b>`; }" },
        { "typescript/xss", "function f(el: HTMLElement, html: string) { el.innerHTML = html; }" },
        { "typescript/xss", "function f(el: Element, s: string) { el.insertAdjacentHTML('beforeend', '<li>' + s + '</li>'); }" },
        { "typescript/xss", "function f(s: string) { document.write(s); }" },
        { "typescript/xss", "function C({ html }: { html: string }) { return <div dangerouslySetInnerHTML={{ __html: html }} />; }" },
        { "typescript/xss", "class C { constructor(private s: DomSanitizer) {} f(u: string) { return this.s.bypassSecurityTrustHtml(u); } }" },
        { "typescript/xss", "function f(el: HTMLElement, row: { name: string }) { el.outerHTML += '<td>' + row.name + '</td>'; }" },

        // Hard-coded credentials
        { "typescript/hardcoded-credential", "const dbPassword = 'hunter2';" },
        { "typescript/hardcoded-credential", "const config = { password: 'Summer2024' };" },
        { "typescript/hardcoded-credential", "class Client { private apiKey =@@ 'k3y-0123456789'; }" },
        { "typescript/hardcoded-credential", "function f(o: { clientSecret: string }) { o.clientSecret =@@ 's3cr3t-value-42'; }" },
        { "typescript/hardcoded-credential", "const conn = 'Server=db.prod;Database=x;User Id=app;Pass@@word=Winter2025;';" },
        { "typescript/hardcoded-credential", "const API_TOKEN =@@ 'tok3n-98765432';" },
        { "typescript/hardcoded-credential", "const headers = { 'x-api-key':@@ 'k3y-0123456789' };" },
    };

    public static TheoryData<string, string> NearMisses => new()
    {
        // Code injection: constants, functions, and methods that happen to be called eval
        { "typescript/code-injection", "const r = eval('1 + 1');" },
        { "typescript/code-injection", "function f(cb: () => void) { setTimeout(cb, 10); }" },
        { "typescript/code-injection", "function f(name: string) { setTimeout(() => run(name), 10); }" },
        { "typescript/code-injection", "function f(o: { eval(x: string): void }, x: string) { o.eval(x); }" },
        { "typescript/code-injection", "import vm from 'vm'; vm.runInNewContext('1 + 1');" },

        // Command injection: no shell, fixed commands, other exec methods, values of unknown origin
        { "typescript/command-injection", "import { execFile } from 'child_process'; function f(host: string) { execFile('ping', ['-c', '1', host]); }" },
        { "typescript/command-injection", "import { exec } from 'child_process'; exec('git status');" },
        { "typescript/command-injection", "function f(re: RegExp, s: string) { re.exec('x' + s); }" },
        { "typescript/command-injection", "import { spawn } from 'child_process'; function f(file: string) { spawn('tar', ['-xf', file]); }" },
        { "typescript/command-injection", "import { exec } from 'child_process'; function f(cmd: string) { exec(cmd); }" },
        { "typescript/command-injection", "function exec(s: string) {} function f(d: string) { exec('ls ' + d); }" },

        // Cross-site scripting: constants, text, sanitized values, other write methods
        { "typescript/xss", "function f(el: HTMLElement) { el.innerHTML = '<b>hi</b>'; }" },
        { "typescript/xss", "function f(el: HTMLElement) { el.innerHTML = ''; }" },
        { "typescript/xss", "function f(el: HTMLElement, s: string) { el.textContent = s; }" },
        { "typescript/xss", "function f(el: HTMLElement, s: string) { el.innerHTML = DOMPurify.sanitize(s); }" },
        { "typescript/xss", "function f(el: HTMLElement, s: string) { const safe = escapeHtml(s); el.innerHTML = `<b>${safe}</b>`; }" },
        { "typescript/xss", "function C() { return <div dangerouslySetInnerHTML={{ __html: '<br/>' }} />; }" },
        { "typescript/xss", "function f(w: { write(s: string): void }, s: string) { w.write(s); }" },
        { "typescript/xss", "const ICON = '<svg/>'; function f(el: HTMLElement) { el.innerHTML = ICON; }" },
        { "typescript/xss", "function f(el: HTMLElement, s: string) { el.innerHTML = policy.createHTML(s); }" },

        // Hard-coded credentials: configuration, empty values, placeholders, names and labels
        { "typescript/hardcoded-credential", "const password = process.env.DB_PASSWORD;" },
        { "typescript/hardcoded-credential", "const form = { password: '' };" },
        { "typescript/hardcoded-credential", "const token = 'lyd_token';" },
        { "typescript/hardcoded-credential", "const passwordLabel = 'Password';" },
        { "typescript/hardcoded-credential", "const config = { password: 'changeme' };" },
        { "typescript/hardcoded-credential", "const field = { type: 'password', autocomplete: 'current-password' };" },
        { "typescript/hardcoded-credential", "fetch(url, { credentials: 'include' });" },
        { "typescript/hardcoded-credential", "const USE_CREDENTIALS = 'use-credentials';" },
        { "typescript/hardcoded-credential", "const aliases = { password: '[type=password]' };" },
        { "typescript/hardcoded-credential", "const conn = `Server=db;Database=x;Pass@@word=${process.env.DB_PASSWORD};`;" },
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
        var rules = TestRules.All.Select(r => r.Id).ToHashSet();

        Assert.Equal(rules, Positives.Select(row => row.Data.Item1).ToHashSet());
        Assert.Equal(rules, NearMisses.Select(row => row.Data.Item1).ToHashSet());
    }

    [Theory]
    [InlineData("function f(el: HTMLElement, s: string) { el.innerHTML = `<i>${s}</i>`; }", Severity.High)]
    [InlineData("function f(el: HTMLElement, s: string) { el.innerHTML = s; }", Severity.Medium)]
    public void Built_html_is_high_and_html_of_unknown_origin_medium(string code, Severity severity) =>
        Assert.Equal(severity, Assert.Single(Analyze(code)).Severity);

    [Fact]
    public void A_local_connection_string_is_low()
    {
        var finding = Assert.Single(Analyze("const conn = 'Server=localhost;Database=x;Pass@@word=Winter2025;';"));

        Assert.Equal(Severity.Low, finding.Severity);
    }

    [Fact]
    public void Plain_javascript_is_analyzed_too()
    {
        var findings = Analyze("const { exec } = require('child_process');\nmodule.exports = (host) => exec('ping ' + host);", TsDialect.JavaScript);

        Assert.Equal("typescript/command-injection", Assert.Single(findings).RuleId);
    }

    internal static List<Finding> Analyze(string code, TsDialect? dialect = null)
    {
        code = code.Replace("@@", string.Empty, StringComparison.Ordinal);
        dialect ??= code.Contains("/>", StringComparison.Ordinal) || code.Contains("</", StringComparison.Ordinal) && code.Contains("return <", StringComparison.Ordinal)
            ? TsDialect.Tsx
            : TsDialect.TypeScript;
        return new TypeScriptAnalyzer(TestRules.All).Analyze("code.ts", code, dialect.Value, TestContext.Current.CancellationToken);
    }
}
