# 0077 — Security hotspots apart from code issues

Status: accepted

## Context

Rules that flag security-sensitive code or configurations requiring human review (such as weak hash algorithms, non-cryptographic PRNGs, permissive CORS, disabled CSRF, or cleartext URLs) were counted and listed together with definite code issues (bugs, maintainability, accessibility, and definite vulnerabilities). Teams could not triage or gate security hotspots separately from code issues.

## Decision

- **Rule-defined classification.** `LydiusRuleAttribute` and `RuleDefinition` gain `IsSecurityHotspot` (default `false`), read by `RuleMetadata` and propagated through each analyzer (`ICSharpRule`, `ITypeScriptRule`, `IJavaRule`, `IHtmlRule`, `ICssRule`, `ISecretRule`) onto `Finding`, `UploadedFinding`, and `FindingRecord`.
- **Two categories alongside advisories.** `FindingKind` (`Sast`, `Sca`, `Secret`) remains the analyzer family. Among non-`Sca` findings, rules with `IsSecurityHotspot = true` produce **security hotspots**; all other non-`Sca` findings (including `Secret` and `eslint/*`) are **code issues**.
- **Rule classification.** Built-in rules are classified so that security-sensitive configuration and review-needed cryptography/API usage (28 rules across C#, TypeScript, Java, and Web) set `IsSecurityHotspot = true`, while definite bugs, maintainability, accessibility, secrets, and injection/deserialization vulnerabilities remain code issues.
- **Counts and migration.** `Analysis` gains `HotspotNewIssues` and `HotspotExistingIssues` (migration `SplitHotspotCounts`, which also marks `IsSecurityHotspot` on stored findings for those rules and backfills counts). `NewIssues` and `ExistingIssues` remain the totals; `CodeNewIssues` and `CodeExistingIssues` subtract both advisories and security hotspots.
- **Quality gate.** `QualityGateCategory` gains `Hotspots = 3`. `Code` counts only non-hotspot, non-advisory issues; `Hotspots` counts only security hotspots; `Advisories` counts `Sca` findings; `All` counts everything. `QualityGate.Evaluate`, `IssueCounts`, and `Blocking` differentiate all four categories.
- **Dashboard.** `GET /api/analyses/{id}/findings` accepts `hotspot=true|false`. The analysis page and project issues page each add a **Security hotspots** tab (`?tab=hotspots` / `?category=hotspots`), the quality gate editor includes **Security hotspots**, and the rules page marks hotspot rules with a badge.

## Consequences

- Existing quality gate conditions without a category (`All`) behave unchanged; conditions using `Code` no longer fail on security hotspots.
- Historical analyses migrated by `SplitHotspotCounts` have their hotspot counts and findings classified automatically.
