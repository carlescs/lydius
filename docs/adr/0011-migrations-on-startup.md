# 0011 — Apply database migrations on startup

Status: accepted

## Context

The API applied EF Core migrations on startup only in Development; anywhere else they were meant to run as a separate deploy step. Lydius ships as two images (ADR 0010) and no migration tool or bundle, so a deployment had no supported way to create or upgrade the schema short of running the API in Development. The compose file and the CI smoke test did exactly that.

## Decision

- **The API migrates on startup, in every environment**, before it serves requests. `Lydius:MigrateOnStartup` (default `true`) turns it off for deployments that apply migrations as their own step, with elevated database rights for example.
- **Only the API migrates.** The worker retries until the schema exists (it already treats a missing schema like any other transient error), so it may start before or alongside the API.
- **Concurrent starts are safe.** EF Core (9+) holds a database lock while it migrates, so several API replicas starting at once apply each migration once; the others wait and find nothing pending.

## Consequences

- Upgrading is pulling the new image and restarting; the schema follows. Migrations must therefore stay safe to run against a live database with the previous version still serving during a rolling update (add before remove).
- A failed migration stops the API at startup, so a bad deployment shows as an unready or crashing container instead of a running API on the wrong schema.
- The API's database user needs DDL rights unless `Lydius:MigrateOnStartup` is `false`.
- Compose and the CI smoke test no longer need `ASPNETCORE_ENVIRONMENT=Development`; the smoke test runs the API in Production, so it covers the migration path real deployments take.
