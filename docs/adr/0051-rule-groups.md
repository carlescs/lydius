# 0051 — Rule groups within a plugin

Status: accepted (M7). Follows ADR 0040 and ADR 0020.

## Context

The built-in plugins hold 88 rules, and more come with every milestone. Settings
→ Rules and a project's Rules tab listed each plugin's rules as one flat list, so related rules (every injection rule,
every accessibility check) were scattered, and turning off a family of rules meant clicking each one.

## Decision

- **Rules name their group** with an optional `Group` on `[LydiusRule]` (for example `Group = "Injection"`). It is plain
  text a plugin chooses, read with the rest of the attribute without running plugin code, and served as `group` in
  `GET /api/rules`. Blank groups count as none. A group is presentation only: it is not part of the rule id, the
  fingerprint or any setting, so plugins may regroup rules freely.
- **The dashboard lists each plugin's rules by group**: groups in alphabetical order, then the rules without a group
  under "Other" (or with no heading when none of the plugin's rules has a group). Settings → Rules shows a heading row
  per group in the plugin's table; a project's Rules tab shows a heading per group with how many of its rules are on,
  and "All on" / "All off" for the group next to the ones for the whole plugin.
- **Every built-in rule has a group**, which `PluginContractTests` checks. The C# and TypeScript plugins share names:
  Injection, Cryptography, Authentication and sessions, Security configuration, Deserialization, Denial of service,
  Reliability and Maintainability. The web plugin uses Security, Accessibility, Reliability and Maintainability; the
  secrets plugin groups by issuer: Cloud providers, Source control and packages, Services, and Keys and credentials.

## Consequences

- Third-party plugins keep working unchanged; their rules are listed as before until they add groups.
- The plugin API version stays 1: `Group` is an optional named argument, and older hosts ignore it.
