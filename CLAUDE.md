# Lydius

Read `docs/PLAN.md` before starting work. Build milestone by milestone, keep tests green before moving on, and update the plan (and add an ADR in `docs/adr/`) when a decision changes.

## Commands

```bash
dotnet build Lydius.slnx
dotnet test --solution Lydius.slnx               # needs PostgreSQL (below) or LYDIUS_TEST_POSTGRES
docker compose -f deploy/docker-compose.yml up -d postgres
dotnet run --project src/Lydius.Api            # http://localhost:5080, needs PostgreSQL
dotnet run --project src/Lydius.Worker         # syncs OSV advisories into PostgreSQL
LYDIUS_TOKEN=lyd_... dotnet run --project src/Lydius.Cli -- scan --path . --server http://localhost:5080
dotnet ef migrations add <Name> --project src/Lydius.Data --output-dir Migrations

cd web && npm start                            # http://localhost:4200, proxies /api to :5080
cd web && npm test
cd web && npx prettier --write "src/**/*.{ts,html,css}"
node --test scripts/release/*.test.mjs scripts/ci/*.test.mjs scripts/site/*.test.mjs
```

## Conventions

- .NET: warnings are errors; NuGet versions only in `Directory.Packages.props`; one test project per src project (`tests/<Project>.Tests`), added when the src project gets code.
- Fingerprints never include line numbers. SCA fingerprints also leave out the package version.
- API auth: `/api/admin/*` needs the admin key (`Lydius:AdminApiKey`) or a signed-in admin (session cookie); `/api/analyses`, `/api/advisories/query`, `/api/project/rules`, `/api/project/issues` and `/api/project/baseline` need a project token, which only reaches its own project (ADR 0030); the dashboard's read endpoints, and dismissing issues (`/api/analyses/{id}/findings/{findingId}/dismissal`; ADR 0032), need a signed-in user or the admin key, and every dashboard page but `/setup` and `/sign-in` needs sign-in (ADR 0015). Users may also sign in with passkeys (`/api/auth/passkey/*`, `/api/auth/passkeys`; ADR 0017), unless an admin turned them off in Settings → Sign-in (`passkeysEnabled` in `/api/admin/settings`; the API then refuses passkey sign-in and registration; ADR 0054) and with OpenID Connect providers that admins set up in Settings → Sign-in (`/api/admin/oidc-providers`, `/api/auth/oidc/*`, `/api/auth/external-logins`; ADR 0053): users are found by the provider's `sub`, never by name or email, and existing users connect a provider only from their account page. `/mcp` takes only personal access tokens (`/api/auth/tokens`), and answers only while an admin turned MCP on in Settings → Server (`/api/admin/settings`; ADR 0031). Every Minimal API endpoint states its access: `RequireAuthorization(...)` on it or its group, or `.AllowAnonymous()` for public ones (sign-in, setup, `/info`); `csharp/missing-authorization` reports the others (ADR 0050). While there are no users the dashboard runs the setup assistant (`/setup`), which creates the first admin with the setup token the API logs at startup (or `Lydius:SetupToken`; ADR 0013).
- CLI code reads environment variables and creates Lydius, GitHub and GitLab clients only through `CliEnvironment`, so tests never see the real CI variables or call GitHub or GitLab.
- `tests/Lydius.EndToEnd.Tests` runs the real CLI against the real API; it references the CLI through the `cli` extern alias.
- Tests that need a database use `tests/Shared/PostgresDatabase.cs` (a throwaway database per fixture); shared test helpers in `tests/Shared` are linked into test projects, not packaged.
- Test fixtures: real OSV advisories in `tests/fixtures/osv`, lockfile repos in `tests/fixtures/sca`, a secrets repo template in `tests/fixtures/secrets`, a vulnerable C# project in `tests/fixtures/csharp`, a vulnerable TypeScript/JavaScript app in `tests/fixtures/typescript` an HTML/CSS site in `tests/fixtures/web` and Cobertura, LCOV and OpenCover reports for a small repo in `tests/fixtures/coverage` (their READMEs list the expected results).
- Never commit a secret-shaped string, not even a fake one: fixtures use `{{name}}` placeholders and tests build values with `tests/Shared/FakeSecrets.cs` (split prefixes like `"sk_" + "live_"`). Push protection and Lydius's own scan would flag them.
- Every secrets rule needs a positive and a near-miss case in `SecretRuleTests` (`tests/Lydius.Rules.Secrets.Tests`; a test enforces it). Check a new rule against third-party code (e.g. `web/node_modules`) for false positives.
- Rules live in plugins (ADR 0040): a class with `[LydiusRule]` (with a `Group`, ADR 0051; and `[RuleParameter]` for settings) in a plugin assembly; built-ins are in `src/Lydius.Rules.CSharp`, `src/Lydius.Rules.Secrets`, `src/Lydius.Rules.TypeScript` and `src/Lydius.Rules.Web`, shipped to `plugins/` by `build/Plugins.targets`. No central list: the server reads plugins through `IRuleRegistry`. The plugins' `PluginTests` snapshot rule ids, so a rename fails a test.
- Every C# rule needs positive and negative cases in `RuleTests` (`tests/Lydius.Rules.CSharp.Tests`; a test enforces it). Rule tests compile source-only, so they also cover unresolved types; credential-shaped test snippets contain `@@` (removed before analysis) so the repository's own scan stays clean.
- Every TypeScript/JavaScript rule needs positive and near-miss cases in `RuleTests` (`tests/Lydius.Rules.TypeScript.Tests`; a test enforces it). Rules are syntactic (tree-sitter, ADR 0043): they see `TsSyntaxTree`/`TsNode`, never the binding, and find sinks through `TsSyntaxTree.Resolve` (imports and `require`). Check a new rule for false positives by running `TypeScriptAnalyzer` directly on `web/node_modules` (scans never include `node_modules`). `build/TreeSitter.targets` keeps only the typescript, tsx, javascript, html and css grammars; a rule needing another grammar must add it there.
- Every HTML and CSS rule needs positive and near-miss cases in `RuleTests` (`tests/Lydius.Rules.Web.Tests`; a test enforces it). Rules implement `IHtmlRule` or `ICssRule` (ADR 0047), read elements through `WebSyntaxTree.Elements()`, and leave template bindings (`HtmlElement.IsBound`) alone; CSS rules also run on `<style>` elements. Check a new rule for false positives on `web/src` and `web/node_modules`, and list it in `tests/fixtures/web/site/README.md` when the fixture has a case.
- Angular: see `docs/adr/0002-frontend-structure.md` (standalone + OnPush + signals, separate `.ts/.html`, `components/services/pipes/directives/models` folders, repeated inside each feature). Feature services return `httpResource`s keyed by signals; page state (filters, page, branch) lives in the query string and reaches pages as inputs (ADR 0006). Spec helpers go in `web/src/app/testing/`.
- Code in the dashboard is shown with `components/code-viewer` (Monaco, loaded lazily by `MonacoLoaderService`; specs use `provideFakeMonaco()` from `web/src/app/testing/monaco.ts`). Snippets uploaded by the CLI are masked by `SecretRedactor` and `SnippetCollector`; never upload code that has not been through them (ADR 0018).
- Styling: Tailwind CSS v4 utilities in templates, no component stylesheets; design tokens and shared primitives (`btn`, `input`, `card`, `table`, ...) live in `web/src/styles.css` (ADR 0016). Dark mode follows the user's theme via `<html data-theme>`, set by `ThemeService`; read `ThemeService.scheme()`, never `prefers-color-scheme` (ADR 0027). Dialogs use `@angular/cdk/dialog` (`DialogService.confirm()` for confirmations), never `window.confirm()`.
- Push notifications (ADR 0028): the API posts only to push services allowed by `PushServiceHosts` (`Lydius:WebPush:AllowedHosts`), never to an endpoint a client sends without that check; sending happens in `PushNotificationWorker`, not in the upload request.
- Commits: no `Co-Authored-By` trailers.
- Commit messages **and PR titles** follow Conventional Commits (`feat:`, `fix:`, `perf:`, `refactor:`, `docs:`, `test:`, `build:`, `ci:`, `chore:`; `!` or a `BREAKING CHANGE:` footer for breaking changes). CI rejects others (`pr-title.yml` checks the title); PRs are squash-merged, so the title plus ` (#N)` becomes the commit on `main` and must fit in 100 characters. `cd web && npm install` installs the git hooks in `lefthook.yml` (a commit-msg check that runs the same lint; ADR 0025).
- Releases are automatic (ADR 0010): `feat` → minor, `fix`/`perf` → patch. Every push to `main` publishes `edge` images; a release also tags the images, pushes the CLI package and creates the GitHub release. Never create `v*` tags by hand; use the Release workflow ("Run workflow") for manual versions.
