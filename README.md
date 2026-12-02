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

```bash
dotnet run --project src/Lydius.Cli -- scan --path /path/to/repo --server http://localhost:5080
```

`lydius scan` finds `packages.lock.json` and `package-lock.json` files, asks the server which dependencies have known vulnerabilities (OSV advisories, synced by the worker), and prints them. Exit codes: `0` passed, `1` quality gate failed (a finding at `--fail-on` severity or above, default `High`), `2` error. The server URL can also come from `LYDIUS_SERVER_URL`.

The first advisory sync downloads OSV's full NuGet and npm exports (the npm one is a few hundred MB), so it takes a few minutes; later syncs only fetch what changed.

## Tests

```bash
docker compose -f deploy/docker-compose.yml up -d postgres   # database-backed tests need it
dotnet test --solution Lydius.slnx
cd web && npm test
```

Database tests create and drop their own databases. To use another server, set `LYDIUS_TEST_POSTGRES` to a connection string whose user may create databases.
