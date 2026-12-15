# 0072 — Repeated issues: one row per issue, its locations folded under it

Date: 2026-12-15
Status: Accepted (builds on ADR 0058; replaces the muted "repeat" rows of the findings table)

## Context

One rule often reports the same message in many places (`csharp/prefer-async` on every `ReadAllText` of a test
project). The findings table listed every place as a full row, so a list of 66 findings read as 66 problems. It then
muted a row whose rule and message matched the row above and cut its message to one line. That read as a layout bug
(an ellipsis that seemed not to fit), gave muted text a second meaning beside "dismissed", and depended on the sort: a
repeat showed only when the server's order happened to put two places next to each other.

## Decision

- **The server keeps repeats together.** `FindingQueries.Sorted` orders the dashboard's lists so findings with the same
  rule, severity and message are next to each other: by default new first, then most severe, then rule, message,
  path and line; by rule, then severity, message, path and line. The `location` sort keeps path order and has no
  repeats. The project issues API (`NewAndSevereFirst`, for the CLI and MCP) is unchanged.
- **The server marks them.** `GET /api/analyses/{id}/findings` sets `repeat` (`key`, `count`, `newCount`) on each
  finding whose rule, severity and message (and, in the default order, newness) it shares with other findings of the
  whole filtered list, or of the opened group (`FindingRepeats`, one extra grouped query per page). The key is a short
  hash, the same on every page, so the dashboard can join a repeat across infinite-scroll pages.
- **The table folds them.** A repeat shows as one row: its severity, a toggle with the full message (and "N new"), the
  rule, and "N locations" in the Location column. It starts folded; opened, it lists its locations below, each a link
  to its finding (with its New and dismissal badges). Findings without `repeat` show as before, always with their full
  message. `findingRows` (`models/finding-rows.ts`) turns loaded findings into these rows for flat and grouped lists;
  open state is kept per group.
- The Location column has a set width, so opening a repeat (whose paths are long) does not shift the table.

## Consequences

- In the default order, new and existing places of one message are two repeats ("2 new", then the older ones), since
  new findings come first.
- A repeat's count covers the whole list, but its locations load with the list's pages (or a group's 50-at-a-time
  rows): an opened repeat lists the locations loaded so far.
- The finding page's previous/next still follow the list's findings, in the same order, folded or not.
