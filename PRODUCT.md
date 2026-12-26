# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Users

Software developers—especially solo developers and small-to-mid-size teams—who self-host their own tooling on a server or NAS (e.g., Synology NAS, Docker host) and want code quality and security checks in CI without managing heavy enterprise infrastructure.

## Product Purpose

Lydius is an open-source, self-hostable code quality and security platform. It runs static analysis (SAST), dependency scanning (SCA), secrets detection, and coverage tracking in CI via the `lydius` CLI, while the server tracks issues across commits, evaluates quality gates, and reports findings back to pull requests and the web dashboard.

Success means developers get fast, trustworthy feedback on every commit and pull request—with minimal setup and zero source-repository lock-in.

## Positioning

- **Simple self-hosting:** Runs via Docker Compose (PostgreSQL + .NET API serving the Angular dashboard) on a personal server or NAS without heavy enterprise setup.
- **Lightweight quality gates & PR reporting:** Enforces clear gates (no new critical/high issues by default, optional coverage thresholds) and posts check runs, summary comments, and inline review comments on GitHub, GitLab, and Azure DevOps.
- **Open-source & CI-first:** Analysis runs where the code already lives (in CI); only findings, coverage, and masked code snippets are uploaded to the server—never the full repository.

## Operating Context

- **CI/CD pipelines:** GitHub Actions, GitLab CI, and Azure DevOps running `lydius scan --path .` against C#, TypeScript, JavaScript, Java, Go, HTML, and CSS codebases.
- **Web surfaces covered:**
  - `web/` — Angular 22 dashboard (projects, analyses, rules, tasks, users, settings, auth, setup) using Tailwind CSS, D3, Monaco Editor, and SignalR live updates (`/api/live`).
  - `site/` — Static HTML/CSS GitHub Pages website and generated rules reference (`site/index.html`, `site/rules.html`, `site/style.css`).
- **AI assistants:** Built-in MCP server allowing coding assistants to list issues, inspect surrounding code, and fix findings using revocable personal access tokens.

## Capabilities and Constraints

- **Analyzers:** Roslyn (C#), TypeScript/JavaScript, Java, Go, HTML, CSS (including accessibility), ESLint report ingestion, SCA via OSV advisories with dependency paths, secrets detection (secrets never printed or uploaded), and Cobertura/LCOV/OpenCover coverage tracking.
- **Triage & Auth:** Dismissals (false positive / accepted risk) follow issues across branches and can be reopened; supports local accounts, WebAuthn passkeys (tied to `Lydius:PublicUrl`), and OpenID Connect SSO.
- **Technical constraints:** Must remain straightforward to self-host behind reverse proxies (nginx, Traefik, Synology NAS) with WebSocket/SSE fallback for SignalR; analysis must stay client-side in CI.

## Brand Commitments

- **Name & Metaphor:** **Lydius** (*lapis Lydius*, the touchstone used to judge gold by the streak it leaves—"Put your code to the touchstone").
- **Existing Assets:** Logo/icon at `site/img/favicon.svg`, light/dark dashboard screenshots at `site/img/overview-light.webp` and `site/img/overview-dark.webp`.

## Evidence on Hand

- `README.md` — Product overview, Docker Compose/local setup, CI workflows, auth, and MCP details.
- `docs/PLAN.md` — Scope and milestones.
- `site/index.html` & `site/style.css` — Live marketing copy, feature breakdown, and generated rule counts.
- `web/` — Incumbent Angular dashboard implementation across `home`, `projects`, `analyses`, `rules`, `tasks`, `users`, `settings`, `auth`, and `setup`.

## Product Principles

1. **Self-hostable by default:** Keep deployment, configuration, and reverse-proxy operation simple enough for one developer on a NAS or single Docker host.
2. **Actionable signal over noise:** Focus on clear quality gates, baseline diffs, and inline PR feedback rather than overwhelming dashboards.
3. **Privacy-preserving CI analysis:** Never require uploading full source repositories; keep scanning in CI and mask secrets.
4. **Open and extensible:** Stay open-source, support standard report formats (ESLint, Cobertura, LCOV, OpenCover), and integrate cleanly with Git hosts and AI assistants.
