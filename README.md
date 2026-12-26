# Lydius

Self-hostable code quality and security platform: static analysis (SAST), dependency scanning (SCA) and secrets detection. Analysis runs in your CI through the `lydius` CLI; the server tracks issues across commits, evaluates quality gates and reports back to pull requests.

> Early development — see [docs/PLAN.md](docs/PLAN.md) for scope and milestones.

Website: https://carlescs.github.io/lydius/ (source in `site/`, ADR 0055).

## Layout

| Path | What |
| --- | --- |
| `src/Lydius.Core` | Domain: `Finding`, `Fingerprint`, `Severity`, `IAnalyzer` |
| `src/Lydius.Analyzers.*` | SCA, secrets, C# (Roslyn), and TypeScript, Java, Go, HTML and CSS (tree-sitter) analyzers |
| `src/Lydius.Cli` | `lydius scan` and `lydius issues` (.NET global tool) |
| `src/Lydius.Api` | ASP.NET Core minimal API |
| `src/Lydius.Worker` | Background jobs (OSV advisory sync) |
| `src/Lydius.Data` | EF Core `DbContext` + migrations (PostgreSQL) |
| `web/` | Angular dashboard |
| `tests/` | xUnit test projects and fixture repos |
| `deploy/` | Docker Compose and Dockerfiles |
| `docs/` | Plan and architecture decision records |
| `site/` | The GitHub Pages website (the rules reference is generated from the rule sources) |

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

The API applies EF Core migrations on startup (set `Lydius:MigrateOnStartup` to `false` to run them as a separate step; see ADR 0011). `npm start` serves the dashboard on http://localhost:4200 with live reload and proxies `/api` to the API.

## First run

Open the dashboard. While the server has no users it shows the setup assistant, which creates the first admin account and signs you in. It asks for a **setup token**, which the API writes to its log at startup:

```bash
docker compose -f deploy/docker-compose.yml logs api | grep "setup token"
# warn: ... Lydius has no users yet. Open the dashboard and enter this setup token to create the first admin: ABCD-EFGH-JKMN-PQRS-TUVW
```

Set `Lydius:SetupToken` (e.g. `Lydius__SetupToken`) to choose the token yourself; it is then not logged. Restarting the API logs a generated token again. Admins add more users under **Users**. Use `POST /api/admin/users/{id}/password` with the admin key if the last admin's password is lost.

Users can add **passkeys** on their account page (fingerprint, face, device PIN or a password manager) and then sign in without a password. Passkeys are tied to the dashboard's host name. Behind a reverse proxy (a Synology NAS, nginx, Traefik...), set `Lydius:PublicUrl` to the dashboard's public address, e.g. `Lydius__PublicUrl=https://lydius.example.com`. The API cannot otherwise tell its public host and scheme, and passkeys made for the wrong one are refused. When they don't match, the account page says which value to set.

The dashboard updates itself through SignalR (`/api/live`, ADR 0056). It uses WebSockets and falls back to server-sent events or long polling, so it works behind any proxy, but WebSockets are smoother: forward the `Upgrade` and `Connection` headers (nginx: `proxy_http_version 1.1; proxy_set_header Upgrade $http_upgrade; proxy_set_header Connection "upgrade";`; on a Synology NAS add them as custom headers in the reverse proxy rule's WebSocket option).

To let people sign in with your **identity provider** (Keycloak, Microsoft Entra ID, Google, Authentik or any other OpenID Connect provider), an admin adds it under **Settings → Sign-in**: its issuer URL, a client ID and secret, and whether the first sign-in creates a Lydius user. Register the redirect URI shown there with the provider (it follows `Lydius:PublicUrl` too). Like passkeys, this needs the dashboard on HTTPS, or on `http://localhost`. Existing users connect the provider from their account page; Lydius never connects accounts by name or email. New users are never admins until an admin makes them one.

## Scanning

1. Create a project (once). Admins do it under **Projects** in the dashboard, or with the admin key:

   ```bash
   curl -X POST http://localhost:5080/api/admin/projects \
     -H "Authorization: Bearer $LYDIUS_ADMIN_KEY" -H "Content-Type: application/json" \
     -d '{"name": "my-app", "repoUrl": "https://github.com/acme/my-app", "mainBranch": "main"}'
   ```

   Either way you get the project's CI token, shown only this once. The admin key is the server's `Lydius:AdminApiKey` setting (`dev-admin-key` in Development and Docker Compose). Admins rename a project, change its main branch, issue a new token or delete it on the project's page (`PATCH`, `POST .../token` and `DELETE` under `/api/admin/projects/{id}`). Other signed-in users and visitors only read.

2. Scan in CI:

   ```bash
   export LYDIUS_SERVER_URL=https://lydius.example.com
   export LYDIUS_TOKEN=lyd_...   # from a CI secret
   lydius scan --path .
   ```

   In GitHub Actions, give the step the workflow's `GITHUB_TOKEN` and Lydius also reports to GitHub: a **Lydius** check run with the gate as its conclusion and new issues as annotations, and on pull requests one summary comment (new and fixed issues, a link to the dashboard) that later scans update, plus a review comment on each new issue that sits on a line the pull request adds (resolved, with a reply saying whether it was fixed, when a later scan no longer reports it as new). Without `GITHUB_TOKEN`, or with `--no-github`, it only sets the exit code.

   ```yaml
   on: [push, pull_request]
   permissions:
     contents: read
     checks: write          # the check run
     pull-requests: write   # the comments
   jobs:
     lydius:
       runs-on: ubuntu-latest
       steps:
         - uses: actions/checkout@v4
         - uses: actions/setup-dotnet@v4
           with: { dotnet-version: 11.0.x }
         # Not on nuget.org yet: `dotnet pack src/Lydius.Cli` and push the package to a feed you use.
         - run: dotnet tool install --global Lydius.Cli --add-source https://your.feed/v3/index.json
         - run: lydius scan --path .
           env:
             LYDIUS_SERVER_URL: https://lydius.example.com
             LYDIUS_TOKEN: ${{ secrets.LYDIUS_TOKEN }}
             GITHUB_TOKEN: ${{ secrets.GITHUB_TOKEN }}
   ```

   In GitLab CI, set `LYDIUS_GITLAB_TOKEN` (a project access token with the `api` scope and the Developer role, stored as a masked CI/CD variable; `CI_JOB_TOKEN` cannot write comments) and Lydius reports to GitLab: a **Lydius** commit status in the pipeline, and in merge request pipelines one summary comment that later scans update, plus a discussion on each new issue that sits on a line the merge request adds. When a later scan no longer reports an issue as new, its discussion is resolved with a reply saying whether it was fixed. Without the token, or with `--no-gitlab`, it only sets the exit code.

   ```yaml
   lydius:
     image: mcr.microsoft.com/dotnet/sdk:11.0
     rules:
       - if: $CI_PIPELINE_SOURCE == "merge_request_event"
       - if: $CI_COMMIT_BRANCH == $CI_DEFAULT_BRANCH
     script:
       - dotnet tool install --global Lydius.Cli --add-source https://your.feed/v3/index.json
       - ~/.dotnet/tools/lydius scan --path .
     variables:
       LYDIUS_SERVER_URL: https://lydius.example.com
       # LYDIUS_TOKEN and LYDIUS_GITLAB_TOKEN: masked CI/CD variables
   ```

   In Azure Pipelines (Azure Repos Git), map the build token into the step and Lydius reports to Azure DevOps: a **lydius** status on the pull request (or the commit), one summary comment that later scans update, and a comment thread on each new issue on a line the pull request adds, resolved with a reply when it is gone. The project's build service needs "Contribute to pull requests" on the repository. Without `SYSTEM_ACCESSTOKEN`, or with `--no-azure-devops`, it only sets the exit code.

   ```yaml
   steps:
     - script: |
         dotnet tool install --global Lydius.Cli --add-source https://your.feed/v3/index.json
         ~/.dotnet/tools/lydius scan --path .
       env:
         LYDIUS_SERVER_URL: https://lydius.example.com
         LYDIUS_TOKEN: $(LYDIUS_TOKEN)              # a secret pipeline variable
         SYSTEM_ACCESSTOKEN: $(System.AccessToken)
   ```

   For pull request builds, add the pipeline as a build validation in the target branch's policies.

   Pull requests from forks get a read-only `GITHUB_TOKEN` (and no secrets), so they get neither. Links in the summary use the URL the CLI reached the server on; set `Lydius:PublicUrl` when that differs from the dashboard's public address.

   With each finding the CLI uploads the few lines of code around it, so the dashboard can show the affected code on the finding's page. Secrets in those lines are masked before they leave the build (every value a secrets rule matches, and the string literals on credential findings' lines). When a scan fixes an issue, the CLI also uploads the lines that replaced its code, masked the same way (never for secrets), so the dashboard can show the fix next to the code as it was (ADR 0041). Pass `--no-snippets` to upload findings only, with no code (ADR 0018).

`lydius scan` finds `packages.lock.json` and `package-lock.json` files (and, for .NET projects without a lockfile, the `obj/project.assets.json` that `dotnet restore` writes, so restore before scanning), Maven projects (`pom.xml`, or better the `dependency-tree.txt` written by `mvn dependency:tree -DoutputFile=dependency-tree.txt`, which adds transitive dependencies) and `gradle.lockfile` files, asks the server which dependencies have known vulnerabilities (OSV advisories, synced by the worker) and uploads the results. Each vulnerable dependency comes with its dependency paths: how it gets into the project, from the direct dependencies that pull it in. The server compares them with the branch's previous analysis (a new branch is compared with the main branch; a merge or pull request with the latest analysis of its target branch, on every push) and applies the quality gate: **no new critical or high issues**. The first analysis of a project is the baseline and always passes.

It also looks for hard-coded secrets (cloud keys, SCM and SaaS tokens, private keys, passwords in URLs and random-looking values assigned to variables such as `password` or `apiKey`). Files that `.gitignore` ignores, binary files and files over 1 MB are skipped. The secret itself is never printed or uploaded. To accept a finding, add a `.lydius-secrets-allowlist` file at the repository root:

```text
# Paths not to check for secrets (globs, relative to the root)
tests/fixtures/**
# A single accepted finding, by fingerprint
3f0c…e91a
```

or put `lydius:allow` in a comment on the line. A secret that was ever committed should be revoked, not just allowed.

For C# it runs Roslyn rules: SQL built from strings (ADO.NET, EF Core raw SQL, Dapper), hard-coded credentials, MD5/SHA-1, `BinaryFormatter` deserialization and disabled TLS certificate validation (see `src/Lydius.Analyzers.CSharp/README.md`). It loads the solutions at the repository root (or `--solution path/to/App.slnx`, or every `.csproj`) with MSBuild, so it needs the .NET SDK; run `dotnet restore` first for full type information. Projects that cannot be loaded are analyzed file by file. To accept a finding, add a comment containing `lydius:allow` on its line or the line above, with the reason.

The C# compiler's own errors and warnings are issues too, with no setup: `compiler/CS0168` and so on, grouped under "Compiler" on the dashboard (errors Medium, warnings Low, so they do not fail the default gate). They are those of your build: `NoWarn`, `WarningsAsErrors`, `.editorconfig` and `#pragma warning` apply. Only restored projects are checked, because without their packages the compiler reports errors the build does not have. `--no-compiler` leaves them out (ADR 0081).

Run it after your tests and it also reads their code coverage: Cobertura, LCOV and OpenCover reports, found by name (`coverage.cobertura.xml`, `cobertura-coverage.xml`, `coverage.opencover.xml`, `lcov.info`, …) or named with `--coverage <path-or-glob>` (repeatable). Several reports are merged, and paths written on another machine are matched to the repository's files. When the branch has a baseline, the CLI diffs against it and measures the coverage of the lines the change adds; this needs the baseline's commit in the clone (`fetch-depth: 0` in GitHub Actions). The quality gate can then require a minimum overall or new-code line or branch coverage, set in Settings or per project. The dashboard's Coverage tab lists files and the lines no test ran; `--no-coverage` skips coverage (ADR 0051).

If the build lints with ESLint, have it write a report and the scan tracks its messages as issues: `npx eslint . --format json --output-file eslint-report.json` (or `--format json-with-metadata`, which adds each rule's documentation link). Reports named `eslint-report.json` or `eslint-results.json` are found anywhere in the repository; name others with `--eslint <path-or-glob>` (repeatable), or skip them with `--no-eslint`. Each message becomes an `eslint/<rule>` issue (errors Medium, warnings Low, so lint alone does not fail the default gate), grouped under "ESLint" on the dashboard; ESLint's own configuration decides which rules run (ADR 0064).

Branch and commit come from `--branch`/`--commit`, `LYDIUS_BRANCH`/`LYDIUS_COMMIT`, CI variables (GitHub Actions, GitLab, Azure Pipelines) or the git checkout. The merge (pull) request comes from `--merge-request`/`--target-branch`, `LYDIUS_MERGE_REQUEST`/`LYDIUS_TARGET_BRANCH`, or the CI's pull request variables. Exit codes: `0` passed, `1` quality gate failed, `2` error (bad arguments, no server or token, server unreachable).

### Reading the issues

`lydius issues` lists the open issues of the token's project, from the latest analysis of its main branch (or `--branch`), new and most severe first. Filter with `--severity High --severity Critical`, `--kind Sast|Sca|Secret`, `--rule csharp/sql-injection`, `--path src/Api/` or `--new-only`; `--limit` (default 50) caps the list and `--json` prints JSON. `lydius issues show <id>` prints one issue with the code around it, or for a vulnerable package how it gets into the project. Both use the same `LYDIUS_SERVER_URL` and `LYDIUS_TOKEN` as `scan`, so a coding agent with the CI token can read what to fix (ADR 0030).

```bash
LYDIUS_TOKEN=lyd_... lydius issues --server https://lydius.example.com --severity High --severity Critical
LYDIUS_TOKEN=lyd_... lydius issues show 1234 --server https://lydius.example.com
```

### Connecting an assistant (MCP)

Lydius has a Model Context Protocol endpoint at `/mcp`, so an assistant such as Claude can list the projects, read their open issues with the code around each one, and fix them. It is off until an admin turns it on in **Settings → Server**. Then each user makes an access token on their **Account** page (it is shown once, with the command to paste) and adds it to their assistant, for example Claude Code:

```bash
claude mcp add --transport http lydius https://lydius.example.com/mcp --header "Authorization: Bearer lydp_..."
```

`list_projects`, `list_issues` and `get_issue` read; `dismiss_issue` dismisses an issue as a false positive or won't fix (with a comment) and `reopen_issue` undoes it, as the token's user. A token reads and triages what its user can; revoke it on the account page (ADR 0031, ADR 0032).

### Dismissing issues

An issue that is not a problem (false positive), or one the team accepts (won't fix), can be dismissed with a comment: from its finding page in the dashboard (**Dismiss**), or by an assistant over MCP. From the branch's next scan on it is left out of open issues (`lydius issues`, `list_issues`) and never fails the quality gate; analyses already made keep their result. A dismissal follows the issue to branches it reaches later, so a false positive dismissed on a pull request stays dismissed once merged. **Reopen** on the finding page undoes it. The findings list hides dismissed findings by default, and can show them (marked) or show only them (ADR 0032).

The first advisory sync downloads OSV's full NuGet, npm and Maven exports (the npm one is a few hundred MB), so it takes a few minutes; later syncs only fetch what changed.

## Tests

```bash
docker compose -f deploy/docker-compose.yml up -d postgres   # database-backed tests need it
dotnet test --solution Lydius.slnx
cd web && npm test
```

Database tests create and drop their own databases. To use another server, set `LYDIUS_TEST_POSTGRES` to a connection string whose user may create databases.

## License

The CLI, the plugin SDK, the analyzers and the built-in rules are under [Apache-2.0](LICENSE-APACHE). The server, the dashboard and everything else are under [AGPL-3.0](LICENSE). [LICENSING.md](LICENSING.md) lists which paths fall under which license.
