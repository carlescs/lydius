# Lydius.Analyzers.Secrets

Finds hard-coded secrets: cloud keys, SCM and SaaS tokens, private keys, passwords in URLs and
high-entropy values assigned to secret-looking variables. `SecretsAnalyzer` runs the `ISecretRule`s it is
given; the rules come from plugins (ADR 0040), the built-in ones from `src/Lydius.Rules.Secrets/SecretRules.cs`.
See `docs/adr/0007-secrets-detection.md` for the design.

- Files ignored by `.gitignore`, binary files and files over 1 MB are skipped.
- `.lydius-secrets-allowlist` at the repository root lists path globs to skip and fingerprints of accepted findings.
- A line containing `lydius:allow` is not reported.
- The secret value is never printed or uploaded.
