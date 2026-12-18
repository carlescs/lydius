# 0076 — C# rules for SonarQube's bugs and vulnerabilities

Status: accepted (extends ADR 0040, ADR 0051 and ADR 0069)

## Context

Teams coming from SonarQube expect its C# bugs and vulnerabilities to be found. Comparing Lydius's 47 C# rules with
the 135 bug and vulnerability rules of SonarAnalyzer.CSharp 10.38 left about 80 uncovered: plain bugs (identical
operands, self-assignment, `x =+ y`, ignored results, broken loops, unsafe locks, invalid format strings) and
cryptography and configuration weaknesses (weak TLS versions and keys, fixed salts and IVs, clear-text protocols).

## Decision

- Add 48 rules to `lydius.csharp`, each its own class with positive and near-miss cases (in `RuleTests.SonarParity.cs`,
  a part of `RuleTests`). Ids say what they find, not SonarQube's keys; `docs/sonarqube-csharp-rules.md` maps keys to
  ids and lists what is still missing.
- Reliability (group Reliability): `identical-operands`, `self-assignment`, `duplicate-condition`, `reversed-operator`,
  `doubled-prefix-operator`, `identical-branches`, `broken-for-loop`, `single-iteration-loop`, `useless-increment`,
  `collection-size-check`, `overwritten-element`, `anonymous-unsubscribe`, `flags-enum-values`, `exception-not-thrown`,
  `finalizer-throws`, `debug-assert-side-effect`, `sql-missing-whitespace`, `float-equality`, `nan-comparison`,
  `ignored-return-value`, `unchecked-stream-read`, `unsafe-lock-object`, `unreleased-lock`, `invalid-format-string`,
  `infinite-recursion`, `equals-without-gethashcode`, `thread-suspend-resume`, `dangerous-get-handle`,
  `thread-static-misuse`, `unexpected-null-return`, `collection-passed-to-itself`, `shift-out-of-range`,
  `integer-division-to-float`, `invalid-regex`, `value-type-reference-equals`, `caller-info-order`.
- Security: `weak-tls-protocol`, `weak-crypto-key`, `weak-password-hashing`, `predictable-iv`, `custom-crypto`
  (Cryptography); `hardcoded-signing-key`, `unauthenticated-ldap`, `empty-database-password` (Authentication and
  sessions); `cleartext-protocol`, `insecure-temp-file`, `world-accessible-file` (Security configuration); `unsafe-code`
  (Security).
- Rules stay syntactic plus the semantic model, like the others: no data flow. Where SonarQube's rule needs data flow
  (S2583, S3655, S4158, S3949, S1226) Lydius has no rule yet. Where a SonarQube rule would be noisy, Lydius narrows it:
  `float-equality` leaves out comparisons with zero and infinities, `flags-enum-values` reports only implicit values
  that are not a single bit, `ignored-return-value` leaves out parsing and materializing calls, `cleartext-protocol`
  only looks at URLs passed to request APIs and leaves out local and documentation hosts, `empty-database-password`
  leaves out local servers and integrated security.
- `csharp/unsafe-code` is off by default (`EnabledByDefault = false`, ADR 0069): unsafe code is a deliberate choice in
  many projects, and teams that want none turn the rule on.
- Severities follow the risk, not SonarQube's: most bugs are Medium or Low, so the default gate (no new Critical or High)
  is not tripped by them; `infinite-recursion`, which always crashes, and the cryptography and credential rules are High.
- SonarQube's code-smell rules (343) are left for later.

## Consequences

- Lydius ships 95 built-in C# rules, and covers 81 of SonarQube's 135 C# bug and vulnerability rules.
- None of the new rules reports anything in Lydius's own source or in the test fixtures, so the fixture expectations
  and the repository's own scan do not change.
