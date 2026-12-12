# 0010 — Release pipeline and semantic versioning

Status: accepted

## Context

Lydius ships three things: the API image (API + dashboard), the worker image, and the CLI as a .NET tool. Versions should follow SemVer and come from the history, without a person bumping a file. The pipeline mirrors the one used by krakarr, so both repositories work the same way.

## Decision

- **Conventional Commits drive the version.** `feat` → minor, `fix`/`perf` → patch, `!` or a `BREAKING CHANGE:` footer → major (minor before 1.0). Other types (`docs`, `test`, `build`, `ci`, `chore`, `refactor`, `style`) don't release. CI lints every commit of a pull request (and of a push to main); pull requests are squash-merged, so the PR title is the commit on main, and the PR title workflow (`.github/workflows/pr-title.yml`) lints the title as GitHub will write it, `title (#number)`, whenever it changes (added after a 135-character title passed review and failed the release on main). A commit-msg hook runs the same lint locally (lefthook since ADR 0025; originally `.githooks/commit-msg`).
- **No dependencies.** `scripts/release/*.mjs` (Node, tested with `node --test`) parse commits, compute the next version from the latest `vX.Y.Z` tag and write grouped release notes. No semantic-release/npm toolchain to keep updated.
- **Version source.** `Directory.Build.props` defaults to `0.0.0-dev`; CI passes `-p:Version=…` (Dockerfiles take a `VERSION` build arg). Builds of main that don't release use `0.0.0-edge.<commit count>+<sha>`, pull request images `0.0.0-pr.<n>`. `/api/info` reports it.
- **Workflows.** `ci.yml` runs on pull requests and as the first stage of `release.yml`, which runs on every push to main: version → images (native amd64 and arm64 runners, pushed by digest, merged into one manifest per image) → CLI package → tag + GitHub release. Images: `ghcr.io/<owner>/lydius` and `ghcr.io/<owner>/lydius-worker`, always tagged `edge` and the short sha; releases add `X.Y.Z`, `X.Y`, `X` (from 1.0) and `latest`. The CLI `.nupkg` is pushed to GitHub Packages and attached to the release. "Run workflow" on Release forces a release (bump, explicit version or prerelease).
- **Pull request checks** also build and smoke-test both images per architecture (PostgreSQL + API + worker: readiness, version, dashboard served, worker stays up), scan them with Trivy (`scripts/ci/trivy-scan.sh`: a job summary that never fails the build; the results also reach Lydius as advisories, ADR 0065), and scan the git history for secrets with Betterleaks (independent of Lydius's own analyzer). The Release workflow scans each published image the same way.

## Consequences

- Never create `v*` tags by hand. History before this pipeline isn't Conventional, so the first `feat`/`fix` merged releases `0.1.0`; a manual run can release earlier.
- Dependabot uses `build(deps)`/`ci(deps)` prefixes, which pass the lint and don't release on their own.
