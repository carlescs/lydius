# 0021 — Five more C# rules

Status: accepted (extends ADR 0008)

## Context

M5 shipped five C# rules (ADR 0008). Other common .NET weaknesses went unreported: shell commands built from input, legacy ciphers, XML parsers that resolve external entities, `System.Random` making secrets, and JWT validation switched off. The constraint is the same as before: a false positive on main blocks every pull request, so each rule reports only what the code makes clear, and grades the rest down.

## Decision

Five rules, listed in `RuleCatalog` and `src/Lydius.Analyzers.CSharp/README.md`:

- `csharp/command-injection` (High, CWE-78): the file name or argument string of `Process.Start(…)`, `new ProcessStartInfo(…)` or `ProcessStartInfo.FileName/Arguments` built from runtime values, using the same local flow as SQL injection (`StringFlow`). A built file name, or arguments for a shell (`cmd`, `sh`, `bash`, PowerShell, … as a constant file name in the same call, initializer or member), is High. Arguments for any other program are **Medium** (argument injection, CWE-88). `ArgumentList` is safe and not reported.
- `csharp/weak-cipher` (High, CWE-327): DES and RC2 (`Create()`, `CryptoServiceProvider` constructors, `SymmetricAlgorithm.Create("DES")`, `CryptoConfig`). Triple DES and ECB (`CipherMode.ECB`, `EncryptEcb`/`DecryptEcb`) are **Medium**: deprecated or risky, but with uses (legacy interop, single-block key wrapping) that are not broken.
- `csharp/xxe` (High, CWE-611): an `XmlUrlResolver` or `XmlSecureResolver` assigned to `XmlResolver` on `XmlDocument`, `XmlReaderSettings` or `XmlTextReader`. `DtdProcessing = DtdProcessing.Parse` and `ProhibitDtd = false` are **Medium**: entity expansion without bound, and external entities only with a resolver, which modern .NET does not set by default.
- `csharp/insecure-random` (Medium, CWE-338): a `System.Random` call (`Next*`, `GetItems`, `GetString`, `Shuffle`) whose result initializes or is assigned to a name that means a secret, or that sits in a member with such a name. Names are split into words (`GenerateApiKey` → generate, api, key) and match secret words (`token`, `password`, `salt`, `nonce`, `otp`, `csrf`, …) or qualified ones (`api key`, `reset code`, `session id`), so `cacheKey`, `tokenizer` and `zipCode` do not count. Other uses of `Random` (jitter, sampling, games) are fine and not reported.
- `csharp/jwt-validation-disabled` (High, CWE-347): on `TokenValidationParameters`, `RequireSignedTokens = false` and a `SignatureValidator` lambda that only constructs a `JwtSecurityToken`/`JsonWebToken`. `ValidateLifetime = false` and `RequireExpirationTime = false` are **Medium** (CWE-613). `ValidateIssuer` and `ValidateAudience` are left alone: turning them off is common, and harmless when the signing key is the application's own.

Rules that check a property assignment share `MemberAssignment`: the member's name and the types it may belong to, resolved or, without restore, by the created or receiver type's written name.

## Consequences

- Like SQL injection, command injection only follows locals: `Process.Start("git", BuildArgs(input))` is missed.
- Insecure randomness depends on naming. A token in a variable called `value` is missed; test helpers named `GenerateToken` that use `Random` for fake data are reported (Medium, and `lydius:allow` or the per-project rule switch handle it).
- The C# fixture has no NuGet packages, so `csharp/jwt-validation-disabled` is covered by `RuleTests` (source-only, unresolved types) but not by the fixture scan.
