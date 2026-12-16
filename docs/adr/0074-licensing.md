# 0074 — Licensing: AGPL-3.0 server, Apache-2.0 CLI and plugin SDK

Date: 2026-12-16
Status: Accepted (resolves the "License" open question in `docs/PLAN.md`)

## Context

`PRODUCT.md` describes Lydius as open-source, but the repository had no license. That meant no one could legally use,
change or share it. Lydius has three audiences with different needs:

- teams that run the **CLI** in their CI, often on proprietary code, and whose legal departments may ban copyleft
  tools from their build;
- authors of **rule plugins** (ADR 0040), who build against `Lydius.Plugins` and `Lydius.Core`;
- operators who **self-host the server**, and possibly cloud providers who might offer it as a service.

## Decision

- **Apache-2.0** for the CLI and everything it ships: `Lydius.Cli`, `Lydius.Core`, `Lydius.Plugins`, `Lydius.Coverage`,
  `Lydius.Analyzers.*` and `Lydius.Rules.*`. It is permissive, so adoption in CI and plugin authoring are easy. Its
  patent grant protects users.
- **AGPL-3.0-only** for everything else: `Lydius.Api`, `Lydius.Worker`, `Lydius.Data`, the `web/` dashboard, tests,
  scripts, deployment files, docs and the website. Anyone who offers a modified server over a network must share their
  changes. That keeps open a hosted or paid offering later.
- `LICENSE` holds the AGPL text, because it covers most of the repository. `LICENSE-APACHE` holds the Apache text, and
  `LICENSING.md` maps paths to licenses. `Directory.Build.props` sets `PackageLicenseExpression`: Apache-2.0 for the
  projects above, AGPL-3.0-only for the rest.
- The Apache-2.0 projects must never reference an AGPL-3.0 project. Today the CLI's dependency graph contains no
  server project.
- "-only" rather than "-or-later", so a future FSF version cannot change the terms without a decision here.
- Contributions are inbound = outbound, with no CLA. Relicensing later (for example, dual licensing) would need the
  contributors' agreement. This is easy while there is one author. Add a CLA before accepting large outside
  contributions if that option matters.

## Alternatives

- **Apache-2.0 or MIT everywhere.** Easiest to adopt, but anyone could sell a closed hosted fork.
- **AGPL-3.0 everywhere.** Strongest protection, but some companies ban AGPL tools in CI, which hurts adoption of the
  CLI. Plugin authors would also be unsure whether their plugins count as derivative works.
- **Source-available licenses (BSL, SSPL, Elastic).** Not open source by the OSI definition, which contradicts
  `PRODUCT.md`.
