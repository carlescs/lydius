# Test fixtures

- `osv/` — real advisories downloaded from OSV (https://osv.dev), used as known-vulnerable test data.
- `sca/` — small repos with lockfiles that reference known-vulnerable package versions:
  - `nuget-app` — `packages.lock.json` with Newtonsoft.Json 12.0.3 (GHSA-5crp-9r3c-p9vr) and System.Text.Encodings.Web 4.5.0 (GHSA-ghhp-997w-qr28).
  - `npm-app` — `package-lock.json` v3 with lodash 4.17.20 (GHSA-35jh-r3h4-6jhm) and minimist 0.0.8 / 1.2.5 (GHSA-xvch-5gv4-984h).
  - `npm-legacy` — the same kind of tree in lockfile v1.
- `csharp/` — a small C# project with known problems for each SAST rule (see its README).
- `typescript/` — a small TypeScript/JavaScript app with known problems for each TypeScript rule (see its README).
- `go/` — a small Go module with common problems the Go rules find (see its README).
- `secrets/` — a repository template with placeholder secrets, filled in at test time (see its README).

Lockfiles are hand-written and trimmed (no integrity hashes); only the fields the parsers read matter.
