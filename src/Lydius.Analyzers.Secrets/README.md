# Lydius.Analyzers.Secrets

Finds hard-coded secrets: cloud keys, SCM and SaaS tokens, private keys, passwords in URLs and
high-entropy values assigned to secret-looking variables. See `SecretRules.cs` for the rules and
`docs/adr/0007-secrets-detection.md` for the design.

- Files ignored by `.gitignore`, binary files and files over 1 MB are skipped.
- `.lydius-secrets-allowlist` at the repository root lists path globs to skip and fingerprints of accepted findings.
- A line containing `lydius:allow` is not reported.
- The secret value is never printed or uploaded.
