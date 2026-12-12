# 0065 — Trivy reports

Status: accepted (extends ADR 0010 and ADR 0064)

## Context

CI scans the Docker images with Trivy (ADR 0010) and prints the result in the job summary, but the vulnerabilities in the
OS packages and the .NET dependencies of an image never reached Lydius: they were not tracked as new or existing, not
gated, not dismissible and not shown next to the NuGet and npm advisories.

## Decision

- **Read reports, don't run Trivy.** Like ESLint (ADR 0064), the build runs Trivy (`trivy image --format json`) and
  Lydius reads the report: `lydius scan --trivy <path-or-glob>` (repeatable), or, without it, the files named
  `trivy-report.json` or `trivy-results.json` in the repository. `--no-trivy` turns this off.
- **Advisories.** A new library, `src/Lydius.Analyzers.Trivy`, turns each (package, vulnerability) into a dependency
  finding (`FindingKind.Sca`), so everything built for advisories applies: the "Dependencies" group, advisory counts
  (ADR 0057), the gate, dismissals, merge request comments and the rule switch `sca/vulnerable-dependency`.
  - rule id: the vulnerability id (`CVE-…`); severity: Trivy's (`UNKNOWN` is Low);
  - message: `ScaFindingMessage` (`libssl3 3.0.1-1 is affected by CVE-…: title. Fixed in 3.0.2-1.`), so the dashboard reads
    the package and versions back;
  - the "file" is the image, without registry, tag or digest (`ghcr.io/o/lydius:edge` → `lydius`), plus the file inside
    the image for language packages (`lydius/app/Lydius.Api.deps.json`): a vulnerable package of an image is in no file
    of the repository, and the name must not change between the pull request's image and the published one;
  - the fingerprint is the vulnerability, that path and the package (with its type), never the version, as for lockfile
    advisories; the same advisory in two reports (two architectures) counts once;
  - the help link is the report's `PrimaryURL` (http(s) only), else the OSV page of the id.
- **CI.** `scripts/ci/trivy-scan.sh` runs Trivy (the table in the log, counts in the job summary, a warning for critical
  vulnerabilities; never a failure) and, with `TRIVY_REPORT_DIR`, keeps each image's full JSON report. The image job
  uploads the amd64 reports as the `trivy-reports` artifact and the Lydius scan job passes them to `--trivy`. The
  image job now runs on pushes to main too (the Release workflow), so the baseline holds the images' vulnerabilities and
  pull requests only show new ones. The Release workflow also scans each published image into its job summary.
- **Released CLI.** The Lydius scan job installs the latest released CLI, so it passes `--trivy` only when that CLI knows
  the option; the first release with this change uploads Trivy results from the next scan on.

## Consequences

- Trivy results are advisories: Settings → Rules switches them off together with the other dependency advisories, and
  the gate's critical and high conditions apply to them. A new critical vulnerability in a base image can fail a pull
  request's gate, unlike the Trivy summary in the job, which only reports.
- Images' packages are not in the dependency list (no ecosystem: Debian packages are neither NuGet nor npm), so the
  dependency pages do not list them; their advisories show in the issue lists.
- Findings are tied to the image name, so renaming an image shows its vulnerabilities as fixed and new again.
- Only fixable vulnerabilities are reported (`--ignore-unfixed`), as in the CI summary.
- Every build of main now also builds and smoke-tests the images in CI, once more than the Release workflow's own
  image build (its cache scope is read too).
