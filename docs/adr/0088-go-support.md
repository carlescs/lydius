# 0088 — Go: tree-sitter rules

Date: 2026-12-26
Status: Accepted (builds on ADR 0040, ADR 0073 and ADR 0079)

## Context

Lydius analysed C#, TypeScript/JavaScript, Java, HTML and CSS. Go is common for the services and tools around them, and
SonarQube has 104 rules for it, most of which one file can decide.

## Decision

- **A tree-sitter host, like Java.** `Lydius.Analyzers.Go` parses `.go` files with the tree-sitter Go grammar
  (`build/TreeSitter.targets` now keeps seven grammars). Running `go vet` or the Go type checker was rejected: the CLI
  must work in any CI job, without a Go toolchain or the module cache.
- **Names are resolved from the imports.** `GoSyntaxTree.Resolve` turns `md5.New` into `crypto/md5.New`, also when the
  import has another name, and returns nothing when a variable or parameter hides the package. Go always writes the
  package before the name, so this is exact for functions and types of other packages. The types of variables are not
  known beyond what the function shows.
- **Files left out**: `vendor/` (other people's code, counted nowhere), generated files (Go's own "Code generated … DO
  NOT EDIT." line), and what `.gitignore` and the size limit exclude.
- **Test files get fewer rules.** `IGoRule.IncludesTests` is false for security rules and rules about sizes: tests use
  fixed passwords and self-signed certificates on purpose, and table tests are long. Go names test files `_test.go`, so
  this needs no setting.
- **85 rules in `Lydius.Rules.Go`** (`lydius.go`), 24 of them, about style, names and sizes, off by
  default. They cover 94 of SonarQube's 104 rules; `docs/sonarqube-go-rules.md` has the mapping and why
  10 are left out. As in ADR 0079 only SonarQube's keys were used, not its texts or code.
- **Injection rules follow a request's data within one function**: from `net/http`, gin, echo, fiber and chi requests
  through local variables to the call. A value that passes through another function is not followed.
- **Checked against 13,702 files** (3.5 million lines: the Go standard library, gin, cobra, caddy, gogs, gitea, pgx, moby,
  consul, Prometheus and Loki) and tightened by reading what was reported, for example testify mocks as identical
  functions, `f - f` to make a NaN, and stubs for other operating systems as empty functions.

## Consequences

- Go projects get code issues with no setup. The first scan after the upgrade reports issues that were there before; a
  project that already has a baseline sees them as new.
- Rules prefer missing a case to reporting a safe one. Security rules that found nothing in those sources are checked
  only by their unit cases.
- Not yet: `go.mod` and `go.sum` dependencies (OSV's `Go` ecosystem) and architecture metrics for Go.
