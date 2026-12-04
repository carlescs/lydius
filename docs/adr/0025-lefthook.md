# 0025 — Share git hooks with lefthook

Status: accepted

## Context

The commit-msg hook that lints Conventional Commits lived in `.githooks/` and only ran for people who remembered `git config core.hooksPath .githooks`. Most clones never ran it, so bad messages surfaced only in CI. Git cannot turn on a repository's hooks by itself; something has to install them.

## Decision

- **lefthook** (`lefthook` npm package, a devDependency of `web/`) manages the hooks, declared in `lefthook.yml` at the repository root. The commit-msg hook runs `node scripts/release/lint-commits.mjs --message-file {1}`, the same lint CI runs, so the lint itself stays dependency-free (ADR 0010).
- **Installed by `npm install`**: `web/package.json` has `"prepare": "lefthook install --reset-hooks-path"`. Everyone who works on the dashboard or runs its tests already runs it. `--reset-hooks-path` clears the old `core.hooksPath` setting, which would otherwise stop lefthook from installing.
- CI and the Docker build use `npm ci --ignore-scripts`, so they install no hooks.
- `.githooks/` is removed.

## Consequences

- One `npm install` in `web/` sets the hooks up; new hooks (e.g. formatting) are added to `lefthook.yml` and reach everyone at their next install.
- Contributors who only touch the .NET code and never run `npm install` still have no hook; CI's lint remains the gate.
- Hooks can be skipped with `git commit --no-verify` or `LEFTHOOK=0`.
