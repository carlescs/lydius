# Lydius

Read `docs/PLAN.md` before starting work. Build milestone by milestone, keep tests green before moving on, and update the plan (and add an ADR in `docs/adr/`) when a decision changes.

## Commands

```bash
dotnet build Lydius.slnx
dotnet test --solution Lydius.slnx
dotnet run --project src/Lydius.Api            # http://localhost:5080, needs PostgreSQL
dotnet run --project src/Lydius.Cli -- scan --path .
dotnet ef migrations add <Name> --project src/Lydius.Data --output-dir Migrations

cd web && npm start                            # http://localhost:4200, proxies /api to :5080
cd web && npm test
cd web && npx prettier --write "src/**/*.{ts,html,scss}"
```

## Conventions

- .NET: warnings are errors; NuGet versions only in `Directory.Packages.props`; one test project per src project (`tests/<Project>.Tests`), added when the src project gets code.
- Fingerprints never include line numbers.
- Angular: see `docs/adr/0002-frontend-structure.md` (standalone + OnPush + signals, separate `.ts/.html/.scss`, `components/services/pipes/directives/models` folders, repeated inside each feature).
- Commits: no `Co-Authored-By` trailers.
