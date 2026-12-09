# 0049 — Rules for OWASP Top 10 gaps

Status: accepted (M5, M8). Extends ADR 0040 and ADR 0043.

## Context

Mapped against the OWASP Top 10 (2025), the C# and TypeScript rules covered injection, cryptography and supply chain
well, but had nothing for open redirects (A01), cookie flags (A02), unsafe JSON deserialization (A08) or swallowed
errors (A10), and the TypeScript rules lagged the C# ones on SSRF, JWT validation, weak ciphers and NoSQL injection.

## Decision

- **Open redirects (CWE-601, Medium).** `csharp/open-redirect`: the controller and page model `Redirect*` methods,
  `Results.Redirect`, `TypedResults.Redirect`, `HttpResponse.Redirect` and `new RedirectResult(…)` inside an HTTP
  handler, with a target that is request input (`WebEndpoint.IsUntrustedInput`). `typescript/open-redirect`:
  `res.redirect` (also Koa's `ctx.redirect` and Fastify's `reply.redirect`), `res.location` and `Location` headers,
  with a target holding request data (`RequestData`). Both leave out a target that starts with a fixed path or host;
  a path needs more than its leading slash, since `"/" + next` becomes `//evil.example`. Both also leave out targets
  checked first in the same function (`IsLocalUrl`, `startsWith`, an allowlist's `includes`/`has`, a `Host` test).
- **Insecure cookies (CWE-1004, CWE-614, Medium).** Flags turned off explicitly are always reported: `HttpOnly`/`Secure =
  false` on `CookieOptions`, `CookieBuilder` or `HttpCookie`, and `CookieSecurePolicy.None`/`HttpOnlyPolicy.None`
  in C#; `httpOnly`/`secure: false` in `res.cookie`, `express-session` and `cookie-session` in TypeScript. A cookie set
  without the flags is reported only when its constant name reads as a session, authentication or token cookie
  (`session`, `token`, `auth`, `jwt`, `refresh`, `remember`, `sid`): defaults on a theme cookie are fine. Options
  built where the rule cannot see them (a parameter, a factory, a spread) and computed values
  (`secure: isProduction`) count as set.
- **`csharp/type-name-handling` (CWE-502, High).** Json.NET `TypeNameHandling` other than `None`, unless the same
  member sets a `SerializationBinder` (or `Binder`); `JavaScriptSerializer` built with a `SimpleTypeResolver`. A new
  rule rather than part of `csharp/binary-formatter`, whose id names a serializer and whose severity (Critical) fits
  formatters that are unsafe whatever the settings.
- **Empty catches (CWE-390, Low).** `csharp/empty-catch` and `typescript/empty-catch`: `catch` blocks with no statements
  and no comment; a comment saying why ignoring is right is enough. C# leaves out `OperationCanceledException` and
  `TaskCanceledException`. TypeScript also reports `.catch(() => {})`, but not handlers that return a value
  (`.catch(() => undefined)`), which the dashboard uses on purpose for best-effort calls.
- **`typescript/ssrf` (CWE-918, High).** `fetch` (global, `node-fetch`, `undici`), `axios` (also its `url` and
  `baseURL` options), `got`, `superagent`, `needle` and `http`/`https` `get`/`request` with a URL holding request
  data, with the same fixed-prefix and check exceptions as open redirects. Unlike `csharp/ssrf` it does not report
  unescaped path segments under a fixed host (Medium there): `RequestData` cannot tell encoded values apart yet.
- **`typescript/nosql-injection` (CWE-943, High).** MongoDB and Mongoose query methods (`find`, `findOne`, `updateOne`,
  `deleteMany`…) whose filter holds request data with nothing in between (`{ user: req.body.user }`, also nested and
  destructured), or is the request data itself (`find(req.query)`): JSON bodies and `qs` query strings carry objects,
  so `{"$ne": null}` matches everything. Values passed through any call (`String(…)`, a sanitizer, a schema) or a
  template are strings and are left out. `$where` conditions built at run time are reported too. `RequestData`
  now also follows shorthand properties (`{ email }`).
- **`typescript/jwt-validation-disabled` (CWE-347).** With `jsonwebtoken`: `verify` allowing `none` or `sign` with it
  (High), `verify` with `ignoreExpiration: true` (Medium), and `decode` in a function (or file) that never calls
  `verify` (Medium).
- **`typescript/weak-cipher` (CWE-327).** `createCipheriv`/`createDecipheriv` with DES, RC2, RC4 or Blowfish (High), Triple
  DES or an ECB mode (Medium), and the removed `createCipher`/`createDecipher` (High), as `csharp/weak-cipher` does.

## Consequences

- On `web/node_modules` (9,413 TypeScript and JavaScript files) the new TypeScript rules other than
  `typescript/empty-catch` find nothing: that code holds no Express handlers, so this checks precision, not recall.
  `typescript/empty-catch` finds 592 empty catch blocks there, all real; libraries use them for feature detection.
  The dashboard had one `.catch(() => {})`, which now says why it ignores the error.
- On the repository's own C# code the new C# rules find nothing; the one empty catch in the test helpers got a comment.
- Projects that use empty catches on purpose and do not want to comment each one turn the rule off; it is Low, so
  it does not fail the quality gate.
- Still open from the Top 10 review (missing `[Authorize]` followed in ADR 0050): CORS in Express, Helmet and HSTS, ASP.NET Identity
  password and lockout options, other unsafe deserializers in Node, logging of secrets, and exception details sent to
  clients.
