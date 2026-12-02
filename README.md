# Lydius

Self-hostable code quality and security platform: static analysis (SAST), dependency scanning (SCA) and secrets detection. Analysis runs in your CI through the `lydius` CLI; the server tracks issues across commits, evaluates quality gates and reports back to pull requests.

> Early development — see [docs/PLAN.md](docs/PLAN.md) for scope and milestones.

## Layout

| Path | What |
| --- | --- |
| `src/Lydius.Core` | Domain: `Finding`, `Fingerprint`, `Severity`, `IAnalyzer` |
| `src/Lydius.Analyzers.*` | SCA, secrets and C# (Roslyn) analyzers |
| `src/Lydius.Cli` | `lydius scan` (.NET global tool) |
| `src/Lydius.Api` | ASP.NET Core minimal API |
| `src/Lydius.Worker` | Background jobs (OSV advisory sync) |
| `src/Lydius.Data` | EF Core `DbContext` + migrations (PostgreSQL) |
| `web/` | Angular dashboard |
| `tests/` | xUnit test projects and fixture repos |
| `deploy/` | Docker Compose and Dockerfiles |
| `docs/` | Plan and architecture decision records |

## Getting started

Prerequisites: .NET 11 SDK, Node.js 22+, Docker.

Whole stack in containers (dashboard and API on http://localhost:5080; the API container also serves the Angular app):

```bash
docker compose -f deploy/docker-compose.yml up --build
```

Or run the database in Docker and the apps locally:

```bash
docker compose -f deploy/docker-compose.yml up -d postgres
dotnet run --project src/Lydius.Api
cd web && npm install && npm start
```

In Development the API applies EF Core migrations on startup. `npm start` serves the dashboard on http://localhost:4200 with live reload and proxies `/api` to the API.

## Scanning

1. Create a project (once). The response contains the project's CI token; it is shown only this once.

   ```bash
   curl -X POST http://localhost:5080/api/admin/projects \
     -H "Authorization: Bearer $LYDIUS_ADMIN_KEY" -H "Content-Type: application/json" \
     -d '{"name": "my-app", "repoUrl": "https://github.com/acme/my-app", "mainBranch": "main"}'
   ```

   The admin key is the server's `Lydius:AdminApiKey` setting (`dev-admin-key` in Development and Docker Compose). A lost token can be replaced with `POST /api/admin/projects/{id}/token`.

2. Scan in CI:

   ```bash
   export LYDIUS_SERVER_URL=https://lydius.example.com
   export LYDIUS_TOKEN=lyd_...   # from a CI secret
   lydius scan --path .
   ```

`lydius scan` finds `packages.lock.json` and `package-lock.json` files, asks the server which dependencies have known vulnerabilities (OSV advisories, synced by the worker) and uploads the results. The server compares them with the branch's previous analysis (a new branch is compared with the main branch) and applies the quality gate: **no new critical or high issues**. The first analysis of a project is the baseline and always passes.

It also looks for hard-coded secrets (cloud keys, SCM and SaaS tokens, private keys, passwords in URLs and random-looking values assigned to variables such as `password` or `apiKey`). Files that `.gitignore` ignores, binary files and files over 1 MB are skipped. The secret itself is never printed or uploaded. To accept a finding, add a `.lydius-secrets-allowlist` file at the repository root:

```text
# Paths not to check for secrets (globs, relative to the root)
tests/fixtures/**
# A single accepted finding, by fingerprint
3f0c…e91a
```

or put `lydius:allow` in a comment on the line. A secret that was ever committed should be revoked, not just allowed.

For C# it runs Roslyn rules: SQL built from strings (ADO.NET, EF Core raw SQL, Dapper), hard-coded credentials, MD5/SHA-1, `BinaryFormatter` deserialization and disabled TLS certificate validation (see `src/Lydius.Analyzers.CSharp/README.md`). It loads the solutions at the repository root (or `--solution path/to/App.slnx`, or every `.csproj`) with MSBuild, so it needs the .NET SDK; run `dotnet restore` first for full type information. Projects that cannot be loaded are analyzed file by file. To accept a finding, add a comment containing `lydius:allow` on its line or the line above, with the reason.

Branch and commit come from `--branch`/`--commit`, `LYDIUS_BRANCH`/`LYDIUS_COMMIT`, CI variables (GitHub Actions, GitLab, Azure Pipelines) or the git checkout. Exit codes: `0` passed, `1` quality gate failed, `2` error (bad arguments, no server or token, server unreachable).

The first advisory sync downloads OSV's full NuGet and npm exports (the npm one is a few hundred MB), so it takes a few minutes; later syncs only fetch what changed.

## Tests

```bash
docker compose -f deploy/docker-compose.yml up -d postgres   # database-backed tests need it
dotnet test --solution Lydius.slnx
cd web && npm test
```

Database tests create and drop their own databases. To use another server, set `LYDIUS_TEST_POSTGRES` to a connection string whose user may create databases.
