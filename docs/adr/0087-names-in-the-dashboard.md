# 0087 — One name for each thing in the dashboard

Status: accepted. Refines ADR 0057 (advisories and code issues).

## Context

The dashboard used "Vulnerabilities", "Advisories" and "Dependency advisories" for the same thing, and "Findings" next to "Code issues" and "issues". A figure called "Vulnerabilities" led to a tab called "Advisories", and a project's "Code issues" were an analysis's "Findings".

## Decision

In what people read (the dashboard, the quality gate's reason and push notifications):

- **Advisory**: a known problem in a dependency. Never "vulnerability" as its name; the word may explain what an advisory is.
- **Issue**: anything Lydius reports, of every kind. Never "finding".
- **Code issues, code smells, security hotspots, advisories**: the four kinds, as tabs, tiles and gate conditions are called.

Code, the API, URLs (`/findings/:id`, `?tab=findings`) and the CLI's output keep "finding": renaming them would break links and scripts for nothing.

## Consequences

- Reasons of quality gates evaluated before keep the text they were stored with.
- Links shared before still work.
