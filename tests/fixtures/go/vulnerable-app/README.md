# Go fixture

A small app with common problems that the `lydius.go` plugin finds, used by `tests/Lydius.Analyzers.Go.Tests`. The
repository's own scan excludes `tests/fixtures/**`.

| File | Line | Rule | Severity |
| --- | --- | --- | --- |
| `internal/store/orders.go` | 11 | `go/hardcoded-credential` | High |
| `internal/store/orders.go` | 18 | `go/sql-injection` | High |
| `internal/store/orders.go` | 26 | `go/empty-block` | Low |
| `internal/tokens/tokens.go` | 16 | `go/insecure-random` | Medium |
| `internal/tokens/tokens.go` | 29 | `go/weak-hash` | Medium |
| `internal/tokens/tokens.go` | 44 | `go/weak-cipher` | High |
| `internal/tokens/tokens.go` | 53 | `go/tls-validation-disabled` | High |
| `internal/web/reports.go` | 12 | `go/command-injection` | High |
| `internal/web/reports.go` | 27 | `go/path-traversal` | High |
| `internal/web/reports.go` | 36 | `go/open-redirect` | Medium |

Not reported:

- `CacheKey` in `tokens.go`: allowed by the `lydius:allow` comment above it.
- `tokens_test.go`: rules about security leave test files alone.
- `kind_string.go`: generated files ("Code generated … DO NOT EDIT.") are skipped.
- `vendor/`: vendored packages are left out.
- The safe variants next to each problem: a query with a placeholder, a command without a shell, `crypto/rand` for the
  session token, SHA-256, `math/rand` for jitter, a handled error and a redirect to a fixed path.
