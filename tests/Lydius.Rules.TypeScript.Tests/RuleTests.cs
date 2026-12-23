using Lydius.Analyzers.TypeScript;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;

namespace Lydius.Rules.TypeScript.Tests;

/// <summary>
/// Each rule on small TypeScript snippets (TSX when they contain JSX). Credential-shaped snippets contain <c>@@</c>,
/// removed before analysis, so neither the secrets analyzer nor the C# rules flag this file when Lydius scans its own
/// repository.
/// </summary>
public sealed partial class RuleTests
{
    public static TheoryData<string, string> Positives => Cases(SonarQubePositives,
        // Code injection
        ("typescript/code-injection",
        [
            "function f(input: string) { return eval(input); }",
            "function f(body: string) { return new Function('a', body); }",
            """function f(name: string) { setTimeout("run('" + name + "')", 10); }""",
            "import vm from 'node:vm'; function f(code: string) { vm.runInNewContext(code, {}); }",
            "const vm = require('vm'); function f(code: string) { return new vm.Script(code); }",
            "function f(x: string) { window.eval(x); }",
        ]),

        // Command injection
        ("typescript/command-injection",
        [
            "import { exec } from 'child_process'; function f(host: string) { exec('ping -c 1 ' + host); }",
            "const cp = require('child_process'); function f(file: string) { cp.execSync(`cat ${file}`); }",
            "import * as cp from 'node:child_process'; function f(dir: string) { const cmd = 'ls ' + dir; cp.exec(cmd); }",
            "import { spawn } from 'child_process'; function f(f: string) { spawn(`tar -xf ${f}`, { shell: true }); }",
            "const { exec: run } = require('child_process'); function f(b: string) { run(`git checkout ${b}`); }",
            "import shell from 'shelljs'; function f(d: string) { shell.exec('rm -rf ' + d); }",
            "import cp from 'child_process'; function f(d: string) { let cmd = 'ls'; cmd += ' ' + d; cp.exec(cmd); }",
        ]),

        // Cross-site scripting
        ("typescript/xss",
        [
            "function f(el: HTMLElement, name: string) { el.innerHTML = `<b>${name}</b>`; }",
            "function f(el: HTMLElement, html: string) { el.innerHTML = html; }",
            "function f(el: Element, s: string) { el.insertAdjacentHTML('beforeend', '<li>' + s + '</li>'); }",
            "function f(s: string) { document.write(s); }",
            "function C({ html }: { html: string }) { return <div dangerouslySetInnerHTML={{ __html: html }} />; }",
            "class C { constructor(private s: DomSanitizer) {} f(u: string) { return this.s.bypassSecurityTrustHtml(u); } }",
            "function f(el: HTMLElement, row: { name: string }) { el.outerHTML += '<td>' + row.name + '</td>'; }",
        ]),

        // Hard-coded credentials
        ("typescript/hardcoded-credential",
        [
            "const dbPassword = 'hunter2';",
            "const config = { password: 'Summer2024' };",
            "class Client { private apiKey =@@ 'k3y-0123456789'; }",
            "function f(o: { clientSecret: string }) { o.clientSecret =@@ 's3cr3t-value-42'; }",
            "const conn = 'Server=db.prod;Database=x;User Id=app;Pass@@word=Winter2025;';",
            "const API_TOKEN =@@ 'tok3n-98765432';",
            "const headers = { 'x-api-key':@@ 'k3y-0123456789' };",
        ]),
        // SQL injection
        ("typescript/sql-injection",
        [
            "function f(db: Pool, id: string) { return db.query('SELECT * FROM users WHERE id = ' + id); }",
            "function f(db: Pool, name: string) { return db.query(`SELECT * FROM users WHERE name = '${name}'`); }",
            "function f(db: Pool, col: string) { const sql = 'SELECT id FROM t ORDER BY ' + col; return db.execute(sql); }",
            "function f(prisma: P, email: string) { return prisma.$queryRawUnsafe(`SELECT * FROM \"User\" WHERE email = '${email}'`); }",
            "const db = require('better-sqlite3')('x.db'); module.exports = (id) => db.prepare('DELETE FROM t WHERE id = ' + id).run();",
            "function f(knex: K, t: string) { return knex.raw(`DROP TABLE ${t}`); }",
        ]),

        // Path traversal
        ("typescript/path-traversal",
        [
            "import fs from 'fs'; app.get('/f', (req, res) => { res.send(fs.readFileSync('uploads/' + req.params.name)); });",
            "import * as path from 'path'; import { readFile } from 'fs/promises'; async function h(req: Request) { return readFile(path.join(root, req.query.file as string)); }",
            "app.get('/d', (req, res) => { res.download(`files/${req.query.f}`); });",
            "app.get('/s', (req, res) => { const { file } = req.params; res.sendFile(path.resolve('public', file)); });",
            "const fs = require('fs'); exports.h = (req, res) => { const p = 'data/' + req.body.name; fs.unlink(p, () => res.end()); };",
            "import fs from 'fs'; function h(req: any) { return fs.promises.readFile(req.query.path); }",
        ]),

        // Empty catch
        ("typescript/empty-catch",
        [
            "function f() { try { run(); } catch (e) {} }",
            "function f() { try { run(); } catch {} }",
            "fetch(url).then(r => r.json()).catch(() => {});",
            "load().catch(function () {});",
        ]),

        // Insecure cookies
        ("typescript/insecure-cookie",
        [
            "app.post('/login', (req, res) => { res.cookie('session', id); });",
            "app.post('/login', (req, res) => { res.cookie('auth_token', token, { httpOnly: true }); });",
            "app.post('/login', (req, res) => { res.cookie('theme', theme, { httpOnly: false }); });",
            "app.post('/login', (req, res) => { const opts = { secure: false, httpOnly: true }; res.cookie('prefs', p, opts); });",
            "import session from 'express-session'; app.use(session({ secret: s, cookie: { secure: false } }));",
            "const cookieSession = require('cookie-session'); app.use(cookieSession({ name: 'sess', keys, httpOnly: false }));",
        ]),

        // JWT validation disabled
        ("typescript/jwt-validation-disabled",
        [
            "import jwt from 'jsonwebtoken'; function f(t: string) { return jwt.verify(t, key, { algorithms: ['HS256', 'none'] }); }",
            "import { sign } from 'jsonwebtoken'; function f(user: User) { return sign({ sub: user.id }, '', { algorithm: 'none' }); }",
            "const jwt = require('jsonwebtoken'); function f(t) { return jwt.verify(t, key, { ignoreExpiration: true }); }",
            "import * as jwt from 'jsonwebtoken'; function user(req: Request) { const claims = jwt.decode(req.headers.authorization); return claims.sub; }",
        ]),

        // NoSQL injection
        ("typescript/nosql-injection",
        [
            "app.post('/login', async (req, res) => { const user = await User.findOne({ name: req.body.name, password: req.body.password }); });",
            "app.post('/login', async (req, res) => { const { email } = req.body; await users.findOne({ email }); });",
            "app.get('/items', async (req, res) => { res.json(await db.collection('items').find(req.query).toArray()); });",
            "app.get('/s', async (req, res) => { await Post.find({ author: { name: req.query.author } }); });",
            "app.get('/s', async (req, res) => { await db.collection('u').find({ $where: `this.name == '${req.query.name}'` }); });",
            "app.delete('/c', async (req, res) => { await Comment.deleteMany({ owner: req.params.owner }); });",
        ]),

        // SSRF
        ("typescript/ssrf",
        [
            "app.get('/proxy', async (req, res) => { const r = await fetch(req.query.url as string); res.send(await r.text()); });",
            "import axios from 'axios'; app.post('/hook', async (req, res) => { await axios.post(req.body.callback, { ok: true }); });",
            "import axios from 'axios'; app.get('/p', async (req, res) => { await axios({ method: 'get', url: req.query.target }); });",
            "import got from 'got'; app.get('/p', async (req, res) => { await got(`https://${req.query.host}/status`); });",
            "import https from 'https'; app.get('/p', (req, res) => { const { target } = req.query; https.get(target, r => r.pipe(res)); });",
        ]),

        // Weak cipher
        ("typescript/weak-cipher",
        [
            "import crypto from 'crypto'; crypto.createCipheriv('des-cbc', key, iv);",
            "import { createCipheriv } from 'node:crypto'; createCipheriv('aes-256-ecb', key, null);",
            "const crypto = require('crypto'); const ALG = 'des-ede3-cbc'; crypto.createDecipheriv(ALG, key, iv);",
            "import crypto from 'crypto'; crypto.createCipher('aes192', password);",
            "import * as crypto from 'crypto'; crypto.createCipheriv('RC4', key, '');",
        ]),

        // Open redirect
        ("typescript/open-redirect",
        [
            "app.get('/login', (req, res) => { res.redirect(req.query.next as string); });",
            "app.get('/go', (req, res) => { res.redirect(302, req.query.to); });",
            "app.get('/go', (req, res) => { const { url } = req.query; res.location(url).sendStatus(302); });",
            "app.get('/go', (req, res) => { res.redirect(`https://${req.params.host}/home`); });",
            "app.get('/go', (req, res) => { res.redirect('/' + req.query.path); });",
            "router.get('/go', async (ctx) => { ctx.redirect(ctx.query.returnTo); });",
            "function h(req, res) { res.writeHead(302, { Location: req.headers.referer }); res.end(); }",
            "function h(req, res) { res.setHeader('Location', req.body.next); res.statusCode = 303; res.end(); }",
        ]),

        // Weak hash
        ("typescript/weak-hash",
        [
            "import crypto from 'crypto'; const h = crypto.createHash('md5').update(s).digest('hex');",
            "import { createHash } from 'node:crypto'; createHash('SHA1');",
            "const { createHmac } = require('crypto'); createHmac('sha1', key);",
            "await crypto.subtle.digest('SHA-1', data);",
        ]),

        // Insecure randomness
        ("typescript/insecure-random",
        [
            "const token = Math.random().toString(36).slice(2);",
            "function generateResetToken() { return Math.floor(Math.random() * 1e9).toString(); }",
            "const makeApiKey = () => Math.random().toString(36);",
            "const session = { csrfToken: Math.random().toString(16) };",
            "class Auth { private salt = Math.random(); }",
            "function f(user: U) { user.passwordResetCode = String(Math.floor(Math.random() * 1000000)); }",
        ]),

        // Prototype pollution
        ("typescript/prototype-pollution",
        [
            "function merge(target: any, source: any) { for (const key in source) { if (typeof source[key] === 'object') { target[key] = merge(target[key] || {}, source[key]); } else { target[key] = source[key]; } } return target; }",
            "const deepMerge = (a, b) => { Object.keys(b).forEach((k) => { a[k] = typeof b[k] === 'object' ? deepMerge(a[k] ?? {}, b[k]) : b[k]; }); return a; };",
            "function extend(t: any, s: any) { for (const [key, value] of Object.entries(s)) { t[key] = value && typeof value === 'object' ? extend(t[key] || {}, value) : value; } return t; }",
            "class Config { merge(into: any, from: any) { for (const k in from) { if (from.hasOwnProperty(k)) into[k] = this.merge(into[k] || {}, from[k]); } return into; } }",
        ]),

        // Regex denial of service
        ("typescript/regex-dos",
        [
            "const email = /^([a-zA-Z0-9]+\\s?)*@x\\.com$/;",
            "const re = /(a+)+$/;",
            "function f(term: string) { return new RegExp('^' + term + '$', 'i'); }",
            "function f(word: string) { return RegExp(`\\\\b${word}\\\\b`); }",
            "const re = new RegExp('(\\\\d+)*x');",
        ]),

        // TLS validation disabled
        ("typescript/tls-validation-disabled",
        [
            "import https from 'https'; const agent = new https.Agent({ rejectUnauthorized: false });",
            "process.env.NODE_TLS_REJECT_UNAUTHORIZED = '0';",
            "axios.get(url, { httpsAgent: new Agent({ rejectUnauthorized: false }) });",
            "const tls = require('tls'); tls.connect(443, host, { checkServerIdentity: () => undefined });",
            "request({ url, strictSSL: false });",
            "process.env['NODE_TLS_REJECT_UNAUTHORIZED'] = 0;",
        ]),

        // Prefer const
        ("typescript/prefer-const",
        [
            "let x = 1;",
            "var count = 42;",
            "function f(items: string[]) { let total = items.length; return total; }",
            "function f() { var items = [1, 2]; items.push(3); return items; }",
            "function f(obj: { a: number; b: number }) { let { a, b } = obj; return a + b; }",
            "function f(items: string[]) { for (let item of items) { console.log(item); } }",
            "function f(obj: Record<string, number>) { for (var key in obj) { console.log(key); } }",
            "let x = 1; function inner(x: number) { x = 2; } return x;",
            "let x = 1; { let x = 2; x = 3; } return x;",
            "export let version = '1.0.0';",
        ]),

        // No explicit any
        ("typescript/no-explicit-any",
        [
            "function f(x: any) { return x; }",
            "function f(x?: any) { return x; }",
            "function f(...args: any[]) { return args; }",
            "function f(): any { return 1; }",
            "const f = (): Promise<any> => fetch(url);",
            "let value: any = 1;",
            "class C { private cache: any; }",
            "interface I { data: any; }",
            "interface I { [key: string]: any; }",
            "type Json = Record<string, any>;",
            "const x = input as any;",
            "const x = <any>input;",
            "const x = input as unknown as any;",
            "const items = new Map<string, any>();",
            "const r = parse<any>(text);",
            "function f<T = any>(x: T) { return x; }",
            "class C implements Handler<any> {}",
            "try { run(); } catch (e: any) { log(e.message); }",
        ]),

        // Architecture: high efferent coupling and low cohesion (LCOM4)
        ("typescript/high-coupling",
        [
            "class C { a: T1; b: T2; c: T3; d: T4; e: T5; f: T6; g: T7; h: T8; i: T9; j: T10; k: T11; l: T12; m: T13; n: T14; o: T15; p: T16; q: T17; r: T18; s: T19; t: T20; u: T21; v: T22; w: T23; x: T24; y: T25; z: T26; }",
        ]),
        ("typescript/low-cohesion",
        [
            "class C { private a = 1; private b = 2; getA() { return this.a; } getB() { return this.b; } }",
            "class C { constructor(private readonly a: number, private readonly b: number) {} getA() { return this.a; } getB() { return this.b; } }",
        ]));

    public static TheoryData<string, string> NearMisses => Cases(SonarQubeNearMisses,
        // Code injection: constants, functions, and methods that happen to be called eval
        ("typescript/code-injection",
        [
            "const r = eval('1 + 1');",
            "function f(cb: () => void) { setTimeout(cb, 10); }",
            "function f(name: string) { setTimeout(() => run(name), 10); }",
            "function f(o: { eval(x: string): void }, x: string) { o.eval(x); }",
            "import vm from 'vm'; vm.runInNewContext('1 + 1');",
        ]),

        // Command injection: no shell, fixed commands, other exec methods, values of unknown origin
        ("typescript/command-injection",
        [
            "import { execFile } from 'child_process'; function f(host: string) { execFile('ping', ['-c', '1', host]); }",
            "import { exec } from 'child_process'; exec('git status');",
            "function f(re: RegExp, s: string) { re.exec('x' + s); }",
            "import { spawn } from 'child_process'; function f(file: string) { spawn('tar', ['-xf', file]); }",
            "import { exec } from 'child_process'; function f(cmd: string) { exec(cmd); }",
            "function exec(s: string) {} function f(d: string) { exec('ls ' + d); }",
        ]),

        // Cross-site scripting: constants, text, sanitized values, other write methods
        ("typescript/xss",
        [
            "function f(el: HTMLElement) { el.innerHTML = '<b>hi</b>'; }",
            "function f(el: HTMLElement) { el.innerHTML = ''; }",
            "function f(el: HTMLElement, s: string) { el.textContent = s; }",
            "function f(el: HTMLElement, s: string) { el.innerHTML = DOMPurify.sanitize(s); }",
            "function f(el: HTMLElement, s: string) { const safe = escapeHtml(s); el.innerHTML = `<b>${safe}</b>`; }",
            "function C() { return <div dangerouslySetInnerHTML={{ __html: '<br/>' }} />; }",
            "function f(w: { write(s: string): void }, s: string) { w.write(s); }",
            "const ICON = '<svg/>'; function f(el: HTMLElement) { el.innerHTML = ICON; }",
            "function f(el: HTMLElement, s: string) { el.innerHTML = policy.createHTML(s); }",
        ]),

        // Hard-coded credentials: configuration, empty values, placeholders, names and labels
        ("typescript/hardcoded-credential",
        [
            "const password = process.env.DB_PASSWORD;",
            "const form = { password: '' };",
            "const token = 'lyd_token';",
            "const passwordLabel = 'Password';",
            "const config = { password: 'changeme' };",
            "const field = { type: 'password', autocomplete: 'current-password' };",
            "fetch(url, { credentials: 'include' });",
            "const USE_CREDENTIALS = 'use-credentials';",
            "const aliases = { password: '[type=password]' };",
            "const conn = `Server=db;Database=x;Pass@@word=${process.env.DB_PASSWORD};`;",
        ]),
        // SQL injection: parameters, tagged templates, values of unknown origin, other exec methods
        ("typescript/sql-injection",
        [
            "function f(db: Pool, id: string) { return db.query('SELECT * FROM users WHERE id = $1', [id]); }",
            "function f(db: Pool, name: string) { return db.query(sql`SELECT * FROM users WHERE name = ${name}`); }",
            "function f(prisma: P, email: string) { return prisma.$queryRaw`SELECT * FROM \"User\" WHERE email = ${email}`; }",
            "function f(db: Pool, sql: string) { return db.query(sql); }",
            "function f(re: RegExp, s: string) { return re.exec('prefix ' + s); }",
            "function f(api: Api, id: string) { return api.query(`/users/${id}`); }",
            "function f(db: Pool) { return db.query('SELECT 1 FROM t WHERE ' + 'a = 1'); }",
        ]),

        // Path traversal: constant paths, base names, checked paths, sendFile with a root
        ("typescript/path-traversal",
        [
            "import fs from 'fs'; app.get('/f', (req, res) => { res.send(fs.readFileSync('static/index.html')); });",
            "import fs from 'fs'; import path from 'path'; app.get('/f', (req, res) => { res.send(fs.readFileSync(path.join('uploads', path.basename(req.params.name)))); });",
            "app.get('/s', (req, res) => { res.sendFile(req.params.file, { root: 'public' }); });",
            "import fs from 'fs'; app.get('/f', (req, res) => { const p = path.resolve(root, req.params.name); if (!p.startsWith(root)) return res.sendStatus(400); res.send(fs.readFileSync(p)); });",
            "import fs from 'fs'; function f(name: string) { return fs.readFileSync('data/' + name); }",
            "function f(cache: Map<string, string>, req: any) { return cache.get(req.params.id); }",
            "import fs from 'fs'; function f(request: { path: string }) { fs.stat(request.path, () => {}); }",
        ]),

        // Empty catch: handled errors, comments, handlers that do something
        ("typescript/empty-catch",
        [
            "function f() { try { run(); } catch (e) { console.error(e); } }",
            "function f() { try { run(); } catch { /* optional feature */ } }",
            "function f() { try { run(); } catch {\n  // localStorage is unavailable in private mode\n} }",
            "load().catch(err => log.warn(err));",
            "load().catch(() => fallback);",
            "load().catch(() => undefined);",
            "load().catch(() => { /* best effort */ });",
            "function catchAll(handler: () => void) { return handler; }",
        ]),

        // Insecure cookies: both flags, computed flags, other cookies, options out of sight, other session settings
        ("typescript/insecure-cookie",
        [
            "app.post('/login', (req, res) => { res.cookie('session', id, { httpOnly: true, secure: true, sameSite: 'lax' }); });",
            "app.post('/login', (req, res) => { res.cookie('session', id, { httpOnly: true, secure: process.env.NODE_ENV === 'production' }); });",
            "app.post('/x', (req, res) => { res.cookie('theme', 'dark'); });",
            "app.post('/login', (req, res) => { res.cookie('session', id, cookieOptions); });",
            "app.post('/login', (req, res) => { res.cookie('session', id, { ...defaults, maxAge: 3600 }); });",
            "import session from 'express-session'; app.use(session({ secret: s, cookie: { secure: true, maxAge: 60000 } }));",
            "function f(jar: Jar) { jar.cookie('session'); }",
        ]),

        // JWT validation: listed algorithms, decode next to verify, other modules
        ("typescript/jwt-validation-disabled",
        [
            "import jwt from 'jsonwebtoken'; function f(t: string) { return jwt.verify(t, key, { algorithms: ['RS256'] }); }",
            "import jwt from 'jsonwebtoken'; function f(t: string) { return jwt.verify(t, key, { ignoreExpiration: false, clockTolerance: 5 }); }",
            "import jwt from 'jsonwebtoken'; async function f(t: string) { const { header } = jwt.decode(t, { complete: true }); const key = await keys.get(header.kid); return jwt.verify(t, key); }",
            "import { jwtDecode } from 'jwt-decode'; function exp(t: string) { return jwtDecode(t).exp; }",
            "function f(codec: Codec, t: string) { return codec.decode(t); }",
        ]),

        // NoSQL injection: converted values, constants, arrays' find, sanitized whole filters
        ("typescript/nosql-injection",
        [
            "app.post('/login', async (req, res) => { await User.findOne({ name: String(req.body.name) }); });",
            "app.post('/login', async (req, res) => { await User.findOne({ name: `${req.body.name}` }); });",
            "app.get('/i', async (req, res) => { await Item.find({ status: 'open' }); });",
            "app.get('/i', (req, res) => { res.json(items.find(i => i.id === req.params.id)); });",
            "app.get('/i', async (req, res) => { const filter = schema.parse(req.query); await Item.find(filter); });",
            "async function byName(name: string) { return User.findOne({ name }); }",
            "app.get('/s', async (req, res) => { await db.collection('u').find({ $where: 'this.age > 18' }); });",
        ]),

        // SSRF: fixed hosts, checked hosts, constants, client-side code without request data
        ("typescript/ssrf",
        [
            "app.get('/u', async (req, res) => { await fetch(`https://api.example.com/users/${req.params.id}`); });",
            "import axios from 'axios'; app.get('/u', async (req, res) => { await axios.get('https://api.example.com/items/' + req.query.id); });",
            "app.get('/p', async (req, res) => { const url = new URL(req.query.url as string); if (!allowedHosts.includes(url.hostname)) return res.sendStatus(400); await fetch(url); });",
            "app.get('/p', async (req, res) => { await fetch('https://status.example.com/health'); });",
            "async function load(url: string) { return (await fetch(url)).json(); }",
            "import axios from 'axios'; app.get('/p', async (req, res) => { await axios.get('/api/items', { params: { q: req.query.q } }); });",
        ]),

        // Weak cipher: modern algorithms, unknown algorithms, other modules
        ("typescript/weak-cipher",
        [
            "import crypto from 'crypto'; crypto.createCipheriv('aes-256-gcm', key, iv);",
            "import crypto from 'crypto'; crypto.createCipheriv('chacha20-poly1305', key, iv, { authTagLength: 16 });",
            "import crypto from 'crypto'; function f(alg: string) { return crypto.createCipheriv(alg, key, iv); }",
            "import { createCipheriv } from 'browserify-cipher'; createCipheriv('des-cbc', key, iv);",
            "import crypto from 'crypto'; crypto.createHash('sha256');",
        ]),

        // Open redirect: fixed paths and hosts, checked URLs, constants, values not from the request
        ("typescript/open-redirect",
        [
            "app.get('/o', (req, res) => { res.redirect(`/orders/${req.params.id}`); });",
            "app.get('/o', (req, res) => { res.redirect('https://shop.example.com/orders/' + req.params.id); });",
            "app.get('/login', (req, res) => { const next = req.query.next as string; if (!next.startsWith('/') || next.startsWith('//')) return res.redirect('/'); res.redirect(next); });",
            "app.get('/go', (req, res) => { const url = new URL(req.query.to as string); if (url.hostname !== 'docs.example.com') return res.sendStatus(400); res.redirect(url.href); });",
            "app.get('/go', (req, res) => { const to = req.query.to as string; if (!allowed.has(to)) return res.sendStatus(400); res.redirect(to); });",
            "app.get('/home', (req, res) => { res.redirect(301, '/dashboard'); });",
            "function go(res: Response, target: string) { res.redirect(target); }",
            "function h(req, res) { res.setHeader('Content-Type', req.query.type); res.end(); }",
        ]),

        // Weak hash: strong algorithms, algorithms of unknown origin, other createHash functions
        ("typescript/weak-hash",
        [
            "import crypto from 'crypto'; crypto.createHash('sha256');",
            "import crypto from 'crypto'; function f(alg: string) { return crypto.createHash(alg); }",
            "await crypto.subtle.digest('SHA-256', data);",
            "function createHash(a: string) {} createHash('md5');",
        ]),

        // Insecure randomness: animations, jitter, ids for display, secure sources
        ("typescript/insecure-random",
        [
            "const delay = Math.random() * 1000;",
            "function shuffle<T>(items: T[]) { return items.sort(() => Math.random() - 0.5); }",
            "const color = `hsl(${Math.random() * 360}, 50%, 50%)`;",
            "const token = crypto.randomUUID();",
            "const cacheKey = Math.random().toString(36);",
            "function C() { return <li key={Math.random()} />; }",
        ]),

        // Prototype pollution: skip lists, shallow copies, constant keys, maps
        ("typescript/prototype-pollution",
        [
            "function merge(t: any, s: any) { for (const key in s) { if (key === '__proto__' || key === 'constructor') continue; t[key] = typeof s[key] === 'object' ? merge(t[key] || {}, s[key]) : s[key]; } return t; }",
            "function assign(t: any, s: any) { for (const key in s) { t[key] = s[key]; } return t; }",
            "function revive(obj: any) { for (const key of Object.keys(obj)) { obj[key] = revive(obj[key]); } return obj; }",
            "function clone(o: any) { const r: any = {}; for (const k in o) { r[k] = typeof o[k] === 'object' ? clone(o[k]) : o[k]; } return r; }",
            "function fill(t: any, depth: number) { t['name'] = 'x'; if (depth) fill(t.child, depth - 1); }",
            "function copy(m: Map<string, unknown>, s: any) { for (const key in s) { m.set(key, typeof s[key] === 'object' ? copy(new Map(), s[key]) : s[key]); } return m; }",
            "function walk(grid: number[][], n: number) { for (let i = 0; i < n; i++) { grid[i] = []; walk(grid, n - 1); } }",
        ]),

        // Regex denial of service: simple patterns, escaped values, values of unknown origin
        ("typescript/regex-dos",
        [
            "const re = /^[a-z]+(\\.[a-z]+)*$/;",
            "const re = /(\\s*,\\s*\\w+)*/;",
            "function f(term: string) { return new RegExp('^' + escapeRegExp(term) + '$'); }",
            "function f(term: string) { const safe = term.replace(/[.*+?^${}()|[\\]\\\\]/g, '\\\\$&'); return new RegExp(`^${safe}`); }",
            "function f(pattern: string) { return new RegExp(pattern); }",
            "const re = new RegExp('^\\\\d{4}-\\\\d{2}$');",
            "function wrap(width: number) { return new RegExp('.{1,' + width + '}', 'g'); }",
            "const units = ['px', 'em']; const re = new RegExp(`(${units.join('|')})$`);",
            "const re = /^0x(_+[0-9a-f]+)*$/;",
        ]),

        // TLS validation disabled: validation on, reading the variable, a real identity check
        ("typescript/tls-validation-disabled",
        [
            "import https from 'https'; const agent = new https.Agent({ rejectUnauthorized: true });",
            "const insecure = process.env.NODE_TLS_REJECT_UNAUTHORIZED === '0';",
            "const agent = new Agent({ rejectUnauthorized: process.env.NODE_ENV === 'production' });",
            "tls.connect(443, host, { checkServerIdentity: (host, cert) => tls.checkServerIdentity(host, cert) });",
            "process.env.NODE_TLS_REJECT_UNAUTHORIZED = '1';",
        ]),

        // Prefer const: already const, reassigned, uninitialized, ambient, var scope/TDZ/single-statement, partial destructuring
        ("typescript/prefer-const",
        [
            "const x = 1;",
            "let x = 1; x = 2;",
            "let x = 1; x += 2;",
            "let x = 0; x++;",
            "let x = 1; const f = () => { x = 2; };",
            "let x = 1; [x] = [2];",
            "let x = 1; ({ x } = { x: 2 });",
            "let x: number;",
            "let x: number; x = 1;",
            "var x;",
            "declare let x: number;",
            "declare global { var g: number; }",
            "for (let i = 0; i < 10; i++) {}",
            "for (let i = 0, len = arr.length; i < len; i++) {}",
            "let x = 0; for (x of [1, 2, 3]) { console.log(x); }",
            "for (let item of items) { item = item.trim(); }",
            "let { a, b } = obj; b = 2;",
            "function f(c: boolean) { if (c) { var x = 1; } return x; }",
            "function f() { console.log(x); var x = 1; }",
            "function f(c: boolean) { if (c) { var x = 1; } else { var x = 2; } return x; }",
            "function f(c: boolean) { if (c) var x = 1; }",
            "function f(x: number) { var x = 1; return x; }",
            "for (var x of items) {} console.log(x);",
        ]),

        // No explicit any: unknown, other types, names containing any, ambient declarations, plain JavaScript
        ("typescript/no-explicit-any",
        [
            "function f(x: unknown) { return x; }",
            "let value: number = 1;",
            "type Company = { anyThing: string };",
            "function f(any: string) { return any; }",
            "const many: Many = load();",
            "const anyValue = items.some(x => x.any);",
            "declare const legacy: any;",
            "declare module 'untyped' { const value: any; export default value; }",
            "declare global { interface Window { analytics: any } }",
            "try { run(); } catch (e: unknown) { log(e); }",
            "// x: any\nconst x = 1;",
            "const s = 'as any';",
        ]),

        // Architecture: low coupling, cohesive methods sharing a field or calling each other
        ("typescript/high-coupling",
        [
            "class C { private a: Foo; private b: Bar; name: string; count: number; }",
        ]),
        ("typescript/low-cohesion",
        [
            "class C { private a = 1; getA() { return this.a; } doubleA() { return this.getA() * 2; } }",
            "class C { private a = 1; private b = 2; }",
        ]));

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

    /// <summary>One row per code snippet, for each rule.</summary>
    private static TheoryData<string, string> Cases((string Rule, string[] Snippets)[] more, params (string Rule, string[] Snippets)[] rules)
    {
        var data = new TheoryData<string, string>();
        foreach (var (rule, snippets) in rules.Concat(more))
        {
            foreach (var snippet in snippets)
            {
                data.Add(rule, snippet);
            }
        }

        return data;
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
