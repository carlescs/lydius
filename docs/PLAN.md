# Lydius — repo plan

> Working name; the final name is still open (see Open questions). Keep names easy to rename: one root namespace `Lydius`, no name strings scattered in code.

**For Claude Code:** read this file before starting work. Build milestone by milestone (see Milestones), keep tests green before moving on, and update this file when a decision changes.

## Overview

Lydius is a self-hostable code quality and security platform, combining SonarQube-style static analysis (SAST) with Snyk-style dependency scanning (SCA) and secrets detection.

Analysis runs **client-side** in the developer's CI through a CLI. The server stores results, tracks issues across commits, evaluates quality gates and reports back to pull requests. Source code never has to leave the customer's build: by default the CLI uploads only a few lines around each finding (and around the code that fixed one; ADR 0041), with secrets masked, and `--no-snippets` turns even that off (ADR 0018).

## MVP scope (v0.1)

**In scope**
- CLI `lydius scan` that runs in CI, uploads results, and exits non-zero when the quality gate fails.
- SCA for **NuGet** (`packages.lock.json`, or `obj/project.assets.json` after a restore), **npm** (`package-lock.json`) and **Maven** (`dependency-tree.txt` from `mvn dependency:tree`, else `pom.xml`; `gradle.lockfile`), matched against OSV advisories (see M11).
- Secrets detection (regex rules + entropy check).
- C# SAST using Roslyn, starting with 5 rules (see M5), now 371.
- TypeScript/JavaScript SAST using tree-sitter, starting with 4 rules (see M8), now 440.
- Java SAST using tree-sitter, starting with 10 rules (see M11), now 517.
- Go SAST using tree-sitter, 85 rules (see M12).
- HTML and CSS rules using tree-sitter, starting with 5 HTML and 3 CSS rules (see M9), now 71 HTML and 50 CSS.
- Code coverage from Cobertura, LCOV and OpenCover reports, overall and on new code, with gate conditions (see M10).
- The C# compiler's errors and warnings, tracked as code issues (see M5).
- ESLint results read from the reports the build writes, tracked as code issues (see M8).
- Server API with PostgreSQL storage, issue tracking by fingerprint, quality gate "no new critical or high issues".
- Angular dashboard: projects, analyses, findings list with filters.
- GitHub integration: check run status + PR comment summary. GitLab merge requests and Azure DevOps pull requests: status, summary comment and comments on new issues' lines (ADR 0025, ADR 0026).

**Out of scope for now**
- Languages other than C#, TypeScript, JavaScript, Java, Go, HTML and CSS (SCSS, Less, Vue and Svelte files included); IaC and container scanning.
- Reachability analysis, autofix pull requests.
- IDE plugin, SSO, multi-tenant billing. (Local users with an admin role came in M7.)

## Architecture

Scan flow:

1. CI runs `lydius scan` in the checked-out repo.
2. The CLI discovers manifests/lockfiles and source files, then runs the analyzers locally (SCA, secrets, C# SAST).
3. Each finding is normalized and given a stable **fingerprint**.
4. The CLI uploads the analysis (commit SHA, branch, findings, dependency list) to the API.
5. The API stores it, diffs fingerprints against the previous analysis on the same branch, or for a merge request against its target branch (new / existing / fixed), and evaluates the quality gate.
6. The gate result goes back to the CLI (exit code) and to GitHub (check run + PR comment) GitLab or Azure DevOps (status, summary comment and line comments).
7. The dashboard reads from the API.

Background: a worker syncs advisories from OSV into PostgreSQL on a schedule. The CLI asks the API which advisories match its dependency list.

Key rules:
- Every analyzer implements one interface: `Task<IReadOnlyList<Finding>> AnalyzeAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct)`.
- Fingerprint = hash of rule id + normalized file path + enclosing symbol + normalized code snippet. **Never** include line numbers.
- Findings serialize to a SARIF-compatible JSON shape so third-party tool output can be imported later.
- Rules come from plugin assemblies in the plugins folder, each describing its rules and settings with attributes; the CLI loads and unloads them, the server only reads their metadata (ADR 0040).

## Tech stack

| Area | Choice |
| --- | --- |
| Backend | .NET 11, ASP.NET Core minimal APIs (see ADR 0001) |
| Data | PostgreSQL + EF Core (migrations in `Lydius.Data`, applied by the API on startup; see ADR 0011) |
| C# analysis | Roslyn (`Microsoft.CodeAnalysis.CSharp.Workspaces`) |
| CLI | `System.CommandLine`, shipped as a .NET global tool |
| Background jobs | `BackgroundService` in `Lydius.Worker` (no queue needed for the MVP) |
| Frontend | Angular 22: standalone components, signals, one file per template/class (see ADR 0002); Tailwind CSS v4, collapsible sidebar, Angular CDK dialogs (see ADR 0016); Monaco editor for code, loaded lazily (see ADR 0018) |
| Tests | xUnit v3 on Microsoft.Testing.Platform + fixture repos with known vulnerabilities; Vitest for the web app |
| Local dev | Docker Compose (Postgres, API serving the dashboard, worker) |
| CI | GitHub Actions: build, test, image smoke tests, secrets scan; semantic releases from Conventional Commits to ghcr.io and GitHub Packages (see ADR 0010); later run `lydius scan` on itself |

## Repo structure

```
/
├─ src/
│  ├─ Lydius.Core/               # domain: Finding, Fingerprint, Severity, IAnalyzer, SARIF models
│  ├─ Lydius.Analyzers.Sca/      # lockfile parsers + advisory matching
│  ├─ Lydius.Analyzers.Secrets/  # secrets host: entropy, allow-list, redaction
│  ├─ Lydius.Analyzers.CSharp/   # Roslyn host for C# rules
│  ├─ Lydius.Analyzers.TypeScript/ # tree-sitter host for TypeScript/JavaScript rules (ADR 0043)
│  ├─ Lydius.Analyzers.Java/     # tree-sitter host for Java rules (ADR 0073)
│  ├─ Lydius.Analyzers.Go/       # tree-sitter host for Go rules (ADR 0088)
│  ├─ Lydius.Analyzers.Web/      # tree-sitter host for HTML and CSS rules (ADR 0047)
│  ├─ Lydius.Analyzers.ESLint/   # ESLint report reader (ADR 0064)
│  ├─ Lydius.Analyzers.Trivy/    # Trivy report reader: image vulnerabilities as advisories (ADR 0065)
│  ├─ Lydius.Plugins/            # rule plugin contract, metadata reader and loader (ADR 0040)
│  ├─ Lydius.Rules.CSharp/       # first-party C# rule plugin
│  ├─ Lydius.Rules.Secrets/      # first-party secrets rule plugin
│  ├─ Lydius.Rules.TypeScript/   # first-party TypeScript/JavaScript rule plugin
│  ├─ Lydius.Rules.Java/         # first-party Java rule plugin
│  ├─ Lydius.Rules.Go/           # first-party Go rule plugin
│  ├─ Lydius.Rules.Web/          # first-party HTML and CSS rule plugin
│  ├─ Lydius.Coverage/           # Cobertura, LCOV and OpenCover readers, report discovery (ADR 0051)
│  ├─ Lydius.Cli/                # `lydius scan`, upload, exit codes
│  ├─ Lydius.Api/                # ASP.NET Core API
│  ├─ Lydius.Worker/             # OSV advisory sync
│  └─ Lydius.Data/               # EF Core DbContext + migrations
├─ web/                          # Angular dashboard
├─ tests/                        # one test project per src project
│  └─ fixtures/                  # small sample repos with known issues
├─ rules/                        # declarative rule definitions (YAML)
├─ build/                        # shared MSBuild targets (Plugins.targets ships plugins to plugins/<name>/; TreeSitter.targets keeps the grammars Lydius uses)
├─ deploy/                      # docker-compose.yml + Dockerfiles
├─ scripts/                     # release (versioning, commit lint) and CI helpers, plain Node
├─ lefthook.yml                 # git hooks (commit-msg lint), installed by `npm install` in web/ (ADR 0025)
├─ docs/
│  ├─ PLAN.md                    # this file
│  └─ adr/                       # architecture decision records
└─ Lydius.slnx                  # XML solution format
```

Shared build settings live in `Directory.Build.props`; NuGet versions are managed centrally in `Directory.Packages.props`.

## Data model

| Entity | Key fields | Notes |
| --- | --- | --- |
| Project | Id, Name, RepoUrl, MainBranch, TokenHash, RuleStates, RuleSettings, SeverityOverrides, AnalysisExclusions, CoverageExclusions, ActiveBranchWindowDays, QualityGate, BranchRetentionRules | One per repository; CI token stored as SHA-256 only; rules it turns on or off (`jsonb`, rule id → Enabled/Disabled, over the server-wide states; ADR 0069); globs of paths left out of the analysis and of coverage (`text[]`; ADR 0061); rule parameter values (`jsonb`, rule id → parameter → value, defaults not stored; ADR 0040); rule severities that win over the server-wide ones (`jsonb`, rule id → severity; ADR 0048); optional active branch window and quality gate override (ADR 0043); optional branch removal rules (ADR 0061) |
| Branch | Id, ProjectId, Name, IsMain | |
| Analysis | Id, BranchId, CommitSha, CreatedAt, BaselineAnalysisId, DependencySnapshotId, MergeRequestId, TargetBranch, GateStatus, GateReason, New/Existing/Fixed/DismissedIssues, Coverable/CoveredLines, Coverable/CoveredBranches, their New* counterparts, CoverageHash | One per scan; coverage totals are null when the scan sent no coverage, per-line coverage lives in `ContentBlob` (ADR 0051); a merge request scan is compared with its target branch (ADR 0025); dismissed issues count for neither new nor existing nor the gate, and counts and gate follow later dismissals (ADR 0033); links to deduplicated dependency snapshot (ADR 0037) |
| Finding | Id, AnalysisId, Fingerprint, RuleId, Kind, Severity, FilePath, Line, EndLine, Message, HelpUri, IsNew, SnippetStartLine, SnippetHash, DependencyPathsHash, ComplexityHash | Snapshot of one scan; large snippet, dependency paths and complexity payloads live in `ContentBlob` by SHA-256 (ADR 0018, 0019, 0036, 0037); default rule URLs are omitted and resolved on read |
| ContentBlob | Hash, Content | Content-addressed (`lz4`-compressed) snippets, dependency paths and complexity payloads shared across scans (ADR 0037) |
| DependencySnapshot | Id, Hash, DependenciesJson | Content-addressed (`lz4`-compressed) canonical dependency graph from lockfiles / NuGet assets files, shared across scans with identical dependencies (ADR 0021, 0037) |
| FixSnippet | AnalysisId, FindingId, SnippetStartLine, SnippetHash, FileRemoved | The code that fixed a baseline finding, as the fixing scan found it; snippet in `ContentBlob` (ADR 0041) |
| Issue | Id, ProjectId, BranchId, Fingerprint, Status, FirstSeen/LastSeen/FixedInAnalysisId, DismissedAt, DismissedBy, DismissedInAnalysisId, DismissalComment | Lifecycle across scans, per branch; Status = Open, Fixed, FalsePositive, WontFix; the last two are dismissals, set by users for a fingerprint on every branch of the project at once, recording the analysis they were made from (ADR 0032, 0033, 0045) |
| Advisory | Id (OSV id), Summary, Severity, Aliases, Modified, Withdrawn | Synced from OSV |
| AdvisoryPackage | AdvisoryId, Ecosystem, Name (normalized), AffectedJson | One per OSV "affected" entry of active (non-withdrawn) advisories; compact `ranges`/`versions` `jsonb` evaluated in code (ADR 0004) |
| AdvisorySyncState | Ecosystem, LastModified, LastSyncedAt | Incremental sync cursor |
| ServerSettings | Id (always 1), McpEnabled, PasskeysEnabled, ActiveBranchWindowDays, AnalysisRetentionDays, BranchRetentionRules, QualityGate, SeverityOverrides, RuleStates | Server-wide settings changed in Settings: MCP switch (ADR 0031), passkey switch (on by default; ADR 0054), active branch window, historical analysis retention days (ADR 0037), branch removal rules by name pattern (ADR 0061), default quality gate policy, coverage conditions included (ADR 0043, 0051), rule severity overrides (ADR 0048), and rules turned on or off for every project (ADR 0069) |
| User | Id, UserName (unique ignoring case), DisplayName, PasswordHash, SecurityStamp, IsAdmin, CreatedAt, LastSignInAt, Theme, NotifyMainGateFailed, NotifyMergeRequestGateFailed, HiddenOverviewProjectIds | Dashboard sign-in; the first admin comes from the setup assistant (ADR 0012); projects hidden from the overview's chart (ADR 0042); an empty PasswordHash for users created by an OpenID Connect sign-in until they set one (ADR 0053) |
| UserPasskey | CredentialId, UserId, Name, PublicKey, SignCount, Transports, IsUserVerified/IsBackupEligible/IsBackedUp, AttestationObject, ClientDataJson, CreatedAt, LastUsedAt | WebAuthn passkeys for passwordless sign-in; deleted with their user (ADR 0017) |
| OidcProvider | Id, Name, Authority, ClientId, ProtectedClientSecret, Scopes, Enabled, AutoCreateUsers, CreatedAt | OpenID Connect providers set up in Settings → Sign-in; the client secret is encrypted with Data Protection (ADR 0053) |
| UserExternalLogin | ProviderId, Subject, UserId, Email, CreatedAt, LastUsedAt | Connects a user to their account at a provider by its `sub` (one per provider and user); deleted with either (ADR 0053) |
| SetupToken | Id (always 1), Token, CreatedAt | Generated while there are no users, logged at startup, deleted when the first admin is created (ADR 0013) |
| PushSubscription | Id, UserId, Endpoint (unique), P256dh, Auth, Name, CreatedAt, LastSentAt | A browser that receives the user's push notifications; deleted with the user or when the push service says it is gone (ADR 0028) |
| WebPushKey | Id (always 1), PublicKey, PrivateKey, CreatedAt | The server's VAPID key pair, created on first use (ADR 0028) |

## Milestones

### M0 — Skeleton
- [x] Solution and projects as in Repo structure
- [x] Docker Compose with PostgreSQL; API and web start locally (compose file written; not yet run end-to-end)
- [x] GitHub Actions: build + test on every push
- [x] Angular shell with routing and an API client

### M1 — SCA
- [x] Parse `packages.lock.json` and `package-lock.json` (direct + transitive; npm lockfile v1–v3)
- [x] .NET projects without a lockfile: read `obj/project.assets.json` from the restore (see ADR 0023)
- [x] OSV sync worker for NuGet and npm advisories (full `all.zip`, then incremental via `modified_id.csv`)
- [x] Version-range matching, with tests against known vulnerable packages
- [x] CLI prints findings and exits 1 on critical/high (`--fail-on` to change the threshold; see ADR 0004)
- [x] Dependency paths: each vulnerable dependency shows how it gets into the project (shortest path from each direct dependency), in the CLI log and on the finding page (ADR 0019)

### M2 — Server
- [x] Upload endpoint and persistence (`POST /api/analyses`, project token auth; projects created via `POST /api/admin/projects`)
- [x] Fingerprint diff: new / existing / fixed issues per branch (a new branch is compared with main)
- [x] Quality gate evaluation returned to the CLI (see ADR 0005)

### M3 — Dashboard
- [x] Projects list, analysis history per branch (`/projects`, `/projects/:id?branch=…`)
- [x] Findings table with filters (severity, rule, new only), kept in the URL (`/analyses/:id?severity=…&ruleId=…&newOnly=true`; see ADR 0006)
- [x] Fixed issues of an analysis in their own tab (`/analyses/:id?tab=fixed`, from `GET /api/analyses/{id}/fixed`): the baseline's findings it no longer reports, each linked to the baseline's finding page so the code shows as it was
- [x] The fix of each fixed issue (`/analyses/:id/fixed/:findingId`): the code as it was next to the code that replaced it, in Monaco's diff editor. The upload response sends back the fixed findings' code, and the CLI uploads, masked, what now stands in its place (`POST /api/analyses/{id}/fixes`); never for secrets (see ADR 0041)
- [x] Finding details with the affected code (`/analyses/:id/findings/:findingId`), shown read-only with the Monaco editor; the CLI uploads masked snippets (see ADR 0018)
- [x] Dependencies of a project in their own tab (`/projects/:id/dependencies?branch=…&view=tree`, next to the analyses tab), as a grid or as a tree, with the advisories affecting each package; the CLI uploads the links between packages (see ADR 0021). Split by ecosystem (npm, NuGet), and the tree's top level holds only direct dependencies (see ADR 0023)
- [x] Overview home page (`/?days=30`, from `GET /api/overview`): quality gates, open issues on main branches by severity and kind, their trend, scans per day, projects and recent analyses at a glance; a project's issues over its latest analyses (`GET /api/branches/{id}/trend`) and an analysis's findings by severity, drawn by our own SVG chart components (see ADR 0028)
- [x] Installable as an app: complete web app manifest with maskable icons, and a service worker that caches the app shell (never API data) and offers a reload when a new version is ready (see ADR 0022)

### M4 — Secrets
- [x] Rules for common key formats (cloud keys, tokens, private keys) + entropy check (14 rules; see ADR 0007)
- [x] Respect `.gitignore` (all analyzers) and an allow-list file (`.lydius-secrets-allowlist`, plus inline `lydius:allow`)

### M5 — C# SAST
- [x] Roslyn host that loads a project or solution (MSBuild, with a source-only fallback; `--solution`; see ADR 0008)
- [x] Rule: SQL built by string concatenation (also interpolation, `string.Format`, `StringBuilder`; ADO.NET, EF Core raw SQL, Dapper)
- [x] Rule: hardcoded credentials
- [x] Rule: weak hashing (MD5, SHA1)
- [x] Rule: `BinaryFormatter` deserialization
- [x] Rule: disabled TLS certificate validation
- [x] Five more rules: command injection, weak ciphers (DES, RC2, Triple DES, ECB), XML external entities, `System.Random` for secrets, disabled JWT validation (ADR 0023)
- [x] Rules: regular expression DoS (built patterns, nested quantifiers) and possible null dereferences (the compiler's nullable analysis, also where the project turns it off; ADR 0024)
- [x] Rule: `async void` methods, local functions and void-returning async lambdas, excluding event handlers (ADR 0034)
- [x] Eleven CWE Top 25 rules: XSS, disabled CSRF validation, path traversal, code injection, unrestricted file upload, unbounded `stackalloc`, disabled input validation, permissive CORS, sensitive data exposure, SSRF and disabled request size limits (ADR 0035)
- [x] Rule: `Path.GetTempFileName()` is insecure (use `Path.GetRandomFileName()`), and a cyclomatic complexity rule (`CyclomaticComplexity` calculation) whose maximum each project sets on its Rules tab, 15 by default (ADR 0036)
- [x] Rule: nested ternary (`?:`) expressions, including chained ternaries (ADR 0038)
- [x] Rules: blocking on tasks, unobserved tasks, and undisposed locals and fields (ADR 0039)
- [x] Rules as self-describing plugins (built-in C# and secrets rules included), loaded from a plugins folder by CLI and server, with per-project settings built from each rule's parameters (ADR 0040)
- [x] Separate cyclomatic (`csharp/cyclomatic-complexity`) and cognitive (`csharp/cognitive-complexity`) complexity rules, each with its own per-project maximum (ADR 0046)
- [x] Rules for correct use of `IDisposable`: disposed objects returned, tasks that outlive their `using`, use after dispose, `Dispose` overrides that skip the base class, and `Dispose` methods that leave a finalizer on (ADR 0062)
- [x] Rule: `lock (this)` and `Monitor.Enter(this)`, which let code outside the class take the same lock (ADR 0075)
- [x] Reliability and security rules covering most of SonarQube's C# bug and vulnerability rules: identical operands and branches, broken loops, ignored results, unsafe locks, invalid format strings and regexes, weak TLS, keys, password hashing and IVs, clear-text protocols and more; the mapping and remaining gaps are in `docs/sonarqube-csharp-rules.md` (ADR 0076)
- [x] The rest of SonarQube's rules for C#, JavaScript, TypeScript, Java, HTML and CSS that one file can decide: bugs, vulnerabilities, hotspots and code smells, with those about style, names and sizes off by default; `docs/sonarqube-*-rules.md` list every rule covered, and why the others are left out (ADR 0079)
- [x] The C# compiler's errors and warnings as `compiler/<id>` code issues, from the compilation the scan already has; errors Medium, warnings Low; only for projects loaded with everything their build has (ADR 0081)
- [ ] Rules that need data flow (always-true conditions, values never read, resources not closed on every path) for Java and TypeScript, or types from other files

### M6 — GitHub integration
- [x] Check run with gate status (posted by the CLI with the workflow's `GITHUB_TOKEN`, on the pull request's head commit, new issues as annotations; see ADR 0009)
- [x] PR comment summarizing new issues (built by the server, one comment per pull request, updated by later scans)
- [x] Merge request analysis: the upload names the merge (pull) request, and every scan of it is compared with the latest analysis of its target branch; GitLab merge requests get a commit status, a summary note and a discussion on each new issue on an added line, resolved when it is gone (ADR 0025)
- [x] GitHub and Azure DevOps pull requests get the same summary and line comments as GitLab, from the CLI with the CI's token (ADR 0026)
- [x] The summary comment is posted on every scanned pull or merge request, clean ones included, so a passed gate shows in the conversation too (ADR 0029)
- [x] Threads a scan resolves get a reply saying whether the issue was fixed or is only no longer new, and reopened threads say so too; GitHub review threads are resolved over GraphQL, with the comment mark as a fallback; a refused GraphQL call is a warning, and a later scan resolves the threads it left open (ADR 0044)
- [x] Project tokens read their project's open issues (`GET /api/project/issues`, `GET /api/project/issues/{id}`), listed by `lydius issues` and shown with their code by `lydius issues show`, so people and coding agents can fix them from the terminal; one query service for every caller, ready for an MCP endpoint (ADR 0030)
- [x] MCP endpoint (`/mcp`, Streamable HTTP, stateless) with read-only tools `list_projects`, `list_issues` and `get_issue`, for personal access tokens that users make on their account page; off until an admin turns it on in Settings → Server (ADR 0031)
- [x] Dismissing issues as false positive or won't fix, with a comment, from the finding page or over MCP (`dismiss_issue`, `reopen_issue`); any signed-in user, recorded with who and when; new issues inherit a dismissal from another branch of the project (ADR 0032)
- [x] Dismissals cover the same code (fingerprint) in every scan of every branch of the project, and dismissed issues no longer count: not in new or existing counts, the gate, the facets, the overview or the charts; earlier analyses are counted again when an issue is dismissed or reopened (ADR 0033)
- [x] An analysis page lists only the dismissals made from its own findings; the project's issues tab lists every dismissed issue of the branch, also those its latest scan no longer reports (ADR 0045)

### M7 — Users
- [x] Users with hashed passwords, cookie sign-in for the dashboard, admin role (see ADR 0012)
- [x] Setup assistant: creates the first admin while the server has no users, with a setup token from the API's log or `Lydius:SetupToken` (ADR 0013)
- [x] User management for admins (`/users`, now `/settings/users`); `/api/admin/*` takes a signed-in admin or the admin key
- [x] Project management for admins in the dashboard: add a project (its token shown once), edit name, repository and main branch, issue a new token, delete (ADR 0014)
- [x] Sign-in required: the dashboard and its read endpoints are for signed-in users (or the admin key); signed-out visitors go to `/sign-in` (ADR 0015)
- [x] Dashboard restyled with Tailwind CSS: collapsible sidebar (a drawer on phones), layouts that work on small screens, adding projects and users, confirmations and other dialogs as Angular CDK modals (ADR 0016)
- [x] A project's pages, the settings' sections and a project's settings are menus in the sidebar that slides in over the main menu, in place of tabs (ADR 0046)
- [x] Passkeys: users add them on their account page and sign in with them (button or autofill), verified by ASP.NET Core Identity's passkey handler; sign-in and setup pages get a split layout with a brand panel (ADR 0017)
- [x] Settings menu for admins: project and user management move from the Projects list and the Users page to `/settings` (projects, users), with redirects from the old pages (ADR 0018)
- [x] One place for status at a glance: the tiles and charts that sat above the Projects list (gates, open issues by project, severity and kind, active branches) move to the overview, merged with its own; the overview reads top to bottom as headline numbers, where the issues are, trends over the chosen range, then failing gates and recent analyses. `/projects` keeps the filterable, sortable list, with a severity menu (`?severity=`) that the overview's severity bar links to
- [x] Rule catalog and rule selection per project: **Settings → Rules** lists every rule; a project's settings get General and Rules tabs to turn rules off; the CLI and the server leave out their findings (ADR 0020)
- [x] Rule severities changed server-wide (Settings → Rules) and per project (a project's Rules tab), each rolled back to the rule's own or the inherited severity; applied by the CLI and again on upload, never to dependency advisories (ADR 0048)
- [x] Rules grouped within their plugin (`Group` on `[LydiusRule]`: Injection, Cryptography, Accessibility, ...), listed by group in Settings → Rules and on a project's Rules tab, which turns a whole group on or off (ADR 0051)
- [x] Light, dark and system themes: each user picks one on their account page, saved on the server and applied on every device (ADR 0027)
- [x] Push notifications on phones and computers (Web Push, through the installed dashboard's service worker) when the quality gate fails on a main branch (on by default) or a merge request (off by default); devices and events on the account page (ADR 0028)
- [x] The overview's "open issues by project" chart shows projects without open issues too, and each user picks the projects it shows (saved on the server; ADR 0042)
- [x] A leaner overview where each figure shows once: tiles for the gates, code issues, code smells, security hotspots and vulnerabilities (each with its severities), one projects table (gate, open counts, coverage) instead of the gate cards and the issues panel, a trend that switches between the kinds, then recent analyses next to the vulnerability feed (ADR 0078)
- [x] Each user arranges their own overview: panels moved, resized and hidden on a grid, with the pointer or the keyboard, saved on the server (ADR 0080)
- [x] Every page headed with its own name under a breadcrumb, a plain answer for things that no longer exist, and a question before leaving with unsaved changes (ADR 0082)
- [x] Going through issues without losing the place: lists as they were left on the way back, the next finding after dismissing one, several dismissed at once, and a tab for the blocking issues (ADR 0083)
- [x] Getting around: a search that jumps to any project or page (Ctrl+K), switching project from the sidebar, a project overview apart from its analyses, and findings that stay in the section they were opened from (ADR 0084)
- [x] Large lists: advisories that start with the ones in your projects, rules by plugin and group with filters and a save bar that stays in view, and the 20 modules that need attention first, with the metrics explained (ADR 0085)
- [x] Page details: wide screens used by tables, blocking issues listed on a merge request, a shorter overview on phones and CI configurations to copy for a new project (ADR 0086)
- [x] One name for each thing in the dashboard: advisories and issues, no longer also vulnerabilities and findings (ADR 0087)
- [x] Sign-in with OpenID Connect providers set up in Settings → Sign-in (several, code flow with PKCE): the first sign-in creates a user unless turned off per provider; existing users connect a provider from their account page, never by name or email; admin rights stay in Users (ADR 0053)
- [x] Admins turn passkeys off for the whole server in Settings → Sign-in (on by default): the API refuses passkey sign-in and registration, and the sign-in and account pages stop offering them; stored passkeys are kept (ADR 0054)
- [x] Analysis and coverage exclusions per project: globs set in a project's settings (Exclusions), read by the CLI with the rules and enforced again on upload; excluded findings are neither new nor fixed (ADR 0060)

### M8 — TypeScript and JavaScript
- [x] tree-sitter host for `.ts`, `.tsx`, `.mts`, `.cts`, `.js`, `.jsx`, `.mjs` and `.cjs` files, skipping declaration, minified, bundled and generated files; sinks resolved through imports and `require`; only the three grammars Lydius uses ship with the CLI (ADR 0043)
- [x] Rules: code injection (`eval`, `new Function`, string timers, `vm`), command injection (`child_process` through a shell, shelljs, execa), XSS (`innerHTML`, `insertAdjacentHTML`, `document.write`, `dangerouslySetInnerHTML`, `bypassSecurityTrust*`) and hard-coded credentials (ADR 0043)
- [x] More rules: SQL built by concatenation, path traversal from request data, weak hashing, `Math.random()` for secrets, prototype pollution in recursive merges, regex DoS and disabled TLS validation (ADR 0043)
- [x] Rules for OWASP Top 10 gaps: open redirects, SSRF, NoSQL injection, insecure cookies, JWT validation, weak ciphers and empty catches (ADR 0049; C# open redirects, cookies, Json.NET `TypeNameHandling` and empty catches too), and C# endpoints without authorization, which honor fallback policies and global filters (ADR 0050)
- [x] ESLint reports (`--format json` or `json-with-metadata`), named with `--eslint` or found as `eslint-report.json`, read as `eslint/<rule>` code issues; errors Medium, warnings Low (ADR 0064)
- [x] Trivy reports (`trivy image --format json`), named with `--trivy` or found as `trivy-report.json`, read as dependency advisories (the image is their file); CI uploads the images' reports (ADR 0065)
- [ ] SCA for `yarn.lock` (v1 and berry) and `pnpm-lock.yaml`

### M9 — HTML and CSS
- [x] tree-sitter host for `.html`, `.htm` and `.css` files and the CSS of `<style>` elements, skipping minified, bundled and generated files; template bindings (`[src]`, `:src`) told apart from attributes (ADR 0047)
- [x] HTML rules: resources and forms on plain HTTP, third-party scripts and stylesheets without Subresource Integrity, `target="_blank"` without `rel="noopener"`, images without `alt`, pages without `lang`; CSS rules: `@import` and `url()` on plain HTTP, duplicate properties, empty rules (ADR 0047)
- [x] More rules: passwords in GET forms, `javascript:` URLs, sandboxes that can escape, form fields without labels, frames without titles, positive `tabindex`, disabled zoom; CSS `:focus` without an outline, invalid hex colors, unknown units (ADR 0048)
- [x] Accessibility rules: buttons and links without names, pages without a title, timed refreshes, `<marquee>` and `<blink>`, focusable elements under `aria-hidden`, unknown ARIA roles and attributes, text spacing locked in inline styles; CSS orientation locks (ADR 0052)
- [ ] SCSS and Less, inline `style` attributes, contrast and headings

### M10 — Code coverage
- [x] Cobertura, LCOV and OpenCover reports read per line (hits, branches), detected from content, merged, and matched to repository files even when written on another machine (ADR 0051)
- [x] `lydius scan --coverage <path-or-glob>`, or reports found by well-known names; coverage of lines changed since the baseline's merge base (`GET /api/project/baseline`, `git diff -U0`) (ADR 0051)
- [x] Gate conditions on overall and new-code line and branch coverage, global and per project; coverage in the merge request summary, the CLI output and the dashboard's Coverage tab (ADR 0051)
- [ ] JaCoCo and Clover reports; coverage trend on the project page

### M11 — Java
- [x] tree-sitter host for `.java` files, skipping generated sources; types resolved from the file's package and imports (`JavaSyntaxTree.IsType`); the java grammar ships with the CLI (ADR 0073)
- [x] Rules: SQL and command injection, weak hashes and ciphers, insecure random values for secrets, unsafe deserialization, XXE, disabled TLS validation, hard-coded credentials, empty catches; checked against the sources of large libraries for false positives (ADR 0073)
- [x] Maven ecosystem: OSV's `Maven` advisories synced by the worker, versions compared as Maven's `ComparableVersion`, descriptions from Maven Central (ADR 0073)
- [x] `dependency-tree.txt` (`mvn dependency:tree`) for the resolved graph, else `pom.xml` direct dependencies with parent properties and `dependencyManagement`; `gradle.lockfile`, direct dependencies taken from the build script (ADR 0073)
- [ ] More rules: path traversal, SSRF, open redirects (#149); Spring Security settings (CSRF off, `permitAll`), cookies (#150)
- [ ] Architecture metrics (coupling, cohesion) for Java (#151)
- [ ] Kotlin (#152); Gradle without a lockfile (#153); CycloneDX SBOMs (#154)

### M12 — Go
- [x] tree-sitter host for `.go` files, skipping generated files and `vendor/`; names resolved from the imports (`GoSyntaxTree.Resolve`); security and size rules leave `_test.go` files alone (ADR 0088)
- [x] 85 rules covering 94 of SonarQube's 104 Go rules (`docs/sonarqube-go-rules.md`), 24 of them about style, names and sizes, off by default; checked against the standard library and large modules for false positives (ADR 0088)
- [ ] Go ecosystem: `go.mod` and `go.sum` dependencies matched against OSV's `Go` advisories
- [ ] Architecture metrics (coupling, cohesion) for Go

### Dashboard polish: lists
- [x] One list toolbar (search, filters, sort, count, chips) on findings, issues, merge requests and users; findings search and sort in the API; group findings by rule group, rule, file or severity (ADR 0058)
- [x] Projects and rule settings on the shared toolbar (ADR 0058)
- [x] Grouping over the whole result on the server: group summaries, and a group's findings when opened (ADR 0058)
- [x] Repeated issues: findings with the same rule, severity and message kept together and shown as one row whose locations fold under it (ADR 0072)
- [ ] Dependencies page on the shared toolbar

### Architecture
- [x] Coupling (Ca, Ce, I) and cohesion (LCOM4) per type, and coupling, abstractness and distance per module, for C# and TypeScript/JavaScript; `high-coupling` and `low-cohesion` rules, off by default (ADR 0068, 0069)
- [x] Dependency graph, main sequence and treemap on the analysis's and the project's Architecture tab (ADR 0068)
- [x] Dependency cycles between modules and between types, computed on read; one colour system from the project's coupling and cohesion limits, with legends; the tab's search, language, diagram, level, selected node and "only cycles" in the query string; an inspector that lists dependencies and dependents and links to the findings (ADR 0071)
- [ ] Focus on one node's neighbourhood; comparison with the previous analysis (new cycles, drift); trends over time

### Worker tasks
- [x] Tasks page (`/tasks`) for the worker's scheduled jobs (advisory sync, retention cleanup): status, last run and result, next run, errors, and an overdue hint; the worker records each run in `scheduled_tasks` and tells the API with PostgreSQL `NOTIFY`, which pushes a `tasks` live update to open dashboards (ADR 0066)

### Branch cleanup
- [x] Branch removal rules by name pattern (`claude/*` after 7 days, `feature/*` after 14, `qa` after 90; first match wins, `0` keeps), server-wide and per project, applied by the retention worker; main branches are never removed (ADR 0061)

## Working agreements

- Finish and test one milestone before starting the next.
- Every analyzer rule has fixture-based tests (a positive and a negative case).
- Record notable decisions as short ADRs in `docs/adr/`.
- Do not add `Co-Authored-By` trailers to commits.

## Open questions

- Final product name (shortlist: Lydius, Katharo, Vartija, Cedazo, Pervigil, Quilate).
- ~~License: open-source core with paid features, or fully proprietary?~~ AGPL-3.0 server, Apache-2.0 CLI, plugin SDK, analyzers and rules (ADR 0074).
- Server-side scanning from SCM webhooks: MVP or later?
- ~~Advisory lookup: CLI asks the API, or downloads an offline snapshot?~~ The CLI asks the API (ADR 0004). An offline snapshot can be added later behind `IAdvisorySource`.
- Multi-tenant from day one, or single-tenant self-hosted first?
- ~~Triage (marking issues FalsePositive or WontFix): which milestone, and who may do it?~~ M6, any signed-in user or the admin key, from the dashboard or over MCP (ADR 0032).
- ~~Dashboard (read) endpoints are still unauthenticated, though users exist (ADR 0012).~~ Reads need a signed-in user or the admin key (ADR 0015).
- ~~SSO (OIDC) next to local passwords and passkeys: when?~~ M7, providers set up in the settings (ADR 0053).
- ~~Real-time dashboard updates: SignalR or polling?~~ SignalR at `/api/live`, invalidation events that make pages refetch (ADR 0056). Several API replicas need a backplane first.
- Passkey-only accounts (no password), and should admins be able to see or remove a user's passkeys? (Users created by an OpenID Connect sign-in have no password until they set one; ADR 0053.)
