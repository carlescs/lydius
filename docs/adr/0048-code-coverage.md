# 0048 — Code coverage

Status: accepted (M10)

## Context

Teams want the quality gate to cover tests as well as issues. In particular, code that a merge request changes should
not be left untested. Coverage tools already write reports, so Lydius only needs to read them. The formats that matter
are Cobertura (coverlet, ReportGenerator, Istanbul/nyc, Jest, Vitest, coverage.py, gcovr), LCOV (Istanbul, c8,
Vitest, gcov) and OpenCover (coverlet, OpenCover, AltCover).

## Decision

- **Reading.** A new library, `src/Lydius.Coverage`, used by the CLI:
  - It reads Cobertura, LCOV and OpenCover. The format is detected from the content: root `<coverage>`, root
    `<CoverageSession>`, or `TN:`/`SF:` lines. Clover's `<coverage><project>` is refused with a message.
  - XML is read in a streaming way with DTDs ignored and no resolver, so a report can never expand entities.
  - It reads hits per line plus branches and covered branches per line. Cobertura methods are skipped, since their
    lines repeat the class's lines. OpenCover modules and methods with `skippedDueTo` are skipped.
  - Several reports are merged: hits add up, and branches take the larger count.
- **Paths.** Report paths are resolved to repository files in this order:
  1. absolute paths under the root;
  2. relative to the report's directory;
  3. relative to the root;
  4. relative to Cobertura `<sources>`;
  5. the longest unique trailing match.

  The last step lets a report written on another machine (`/home/runner/…`, `C:\agent\…`) still match. Files that
  match nothing are counted and reported, not uploaded.
- **Finding reports.** `lydius scan --coverage <path-or-glob>` can be repeated. Without it, the scan looks for
  well-known names anywhere in the repository, including git-ignored folders but never `.git`, `node_modules` or
  `--exclude`d paths. The names are `coverage.cobertura.xml`, `cobertura-coverage.xml`, `cobertura.xml`,
  `coverage.opencover.xml`, `opencover.xml`, `lcov.info` and `coverage.lcov`. `--no-coverage` turns this off.
- **New code.** Before the upload, the CLI asks the server which analysis will be the baseline
  (`GET /api/project/baseline?branch=&targetBranch=`, project token; 204 on a first analysis). It then diffs the
  working tree against `merge-base(baseline commit, HEAD)` with `git diff -U0` and sends the added and changed line
  numbers of each covered file. In a shallow clone without the baseline commit, it warns (suggesting
  `fetch-depth: 0`) and sends no new-code data. Older servers answer 404, which means no new-code data either.
- **Upload.** `AnalysisUploadRequest.Coverage` is optional. Each file sends `[line, hits]` or
  `[line, hits, branches, covered]` entries plus its changed lines. Limits are 100,000 files and 2,000,000 lines, which
  keeps a request under Kestrel's default body size. The server validates the data, then keeps:
  - totals on `Analysis` (lines, branches, and their new-code counterparts; null when not measured);
  - the per-line data as an lz4 `ContentBlob` (`Analysis.CoverageHash`), which retention keeps while an analysis
    refers to it.
- **Gate.** `QualityGatePolicy.Coverage` holds up to four conditions: scope (overall or new code) × metric (lines or
  branches) ≥ a minimum percent. They are set globally and per project, like the issue conditions (ADR 0043). A
  condition passes when there is nothing to measure: no report, no baseline, or no coverable line changed. The gate
  reason says so. Failures read "new-code line coverage 66.7% (min 80%)".
- **Showing it.**
  - The CLI prints the totals.
  - The merge request summary adds a coverage line and a collapsed table of changed lines that no test ran.
  - The dashboard adds a Coverage stat, a project column and a Coverage tab on the analysis page. The tab has the
    totals and the files, which can be filtered, limited to changed files, sorted and paged
    (`?tab=coverage&file=&newOnly=&sort=&page=`). A file opens to list its uncovered lines and its uncovered changed
    lines as ranges.

## Consequences

- The dashboard never receives the source (ADR 0018), so coverage is shown as line ranges, not on annotated code.
- New-code coverage needs the baseline commit in the clone. CI jobs that check out one commit must fetch more history.
- Line numbers come from the reports and the working tree at scan time. Reports from a different commit give wrong
  results, which Lydius cannot detect.
- JaCoCo, Clover and other formats are later work. Adding one is a parser and a detection rule.
