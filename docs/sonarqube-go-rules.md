# SonarQube Go rules and Lydius

How Lydius's built-in Go rules (`lydius.go`) line up with SonarQube's (December 2026).

The keys are SonarQube's, with the repository they come from: `go`, `gosecurity` (injection found by data flow) and
`goarchitecture`. Lydius's titles, texts and code are its own. A Lydius rule can be narrower than the one of SonarQube:
where a rule would need types or data flow, Lydius reports only what one file shows to be wrong (ADR 0079). In
particular:

- The `gosecurity` rules follow a request's data through the variables of one function, not into other functions.
- `S2612` reports files that everyone can change (0666, 0777), not those that everyone can only read, which is what
  `os.Create` and most Go programs make.

Rules about style, names and sizes are off by default (ADR 0069), marked below.

## Covered

94 of 104 rules.

| SonarQube | Lydius |
| --- | --- |
| go:S100 | `go/function-naming` (off) |
| go:S103 | `go/line-too-long` (off) |
| go:S104 | `go/file-too-long` (off) |
| go:S107 | `go/too-many-parameters` (off) |
| go:S108 | `go/empty-block` |
| go:S117 | `go/variable-naming` (off) |
| go:S122 | `go/several-statements-per-line` (off) |
| go:S126 | `go/else-if-without-else` (off) |
| go:S131 | `go/switch-without-default` (off) |
| go:S134 | `go/deep-nesting` (off) |
| go:S138 | `go/function-too-long` (off) |
| go:S978 | `go/shadowed-builtin` |
| go:S1067 | `go/complex-condition` (off) |
| go:S1110 | `go/redundant-parentheses` |
| go:S1116 | `go/empty-statement` |
| go:S1125 | `go/redundant-boolean-literal` |
| go:S1134 | `go/todo-comment` (off) |
| go:S1135 | `go/todo-comment` (off) |
| go:S1145 | `go/constant-condition` |
| go:S1151 | `go/long-switch-case` (off) |
| go:S1186 | `go/empty-function` |
| go:S1192 | `go/duplicate-string-literal` (off) |
| go:S1313 | `go/hardcoded-ip` |
| go:S1314 | `go/octal-literal` |
| go:S1451 | `go/missing-license-header` (off) |
| go:S1479 | `go/too-many-switch-cases` (off) |
| go:S1656 | `go/self-assignment` |
| go:S1763 | `go/unreachable-code` |
| go:S1764 | `go/identical-operands` |
| go:S1821 | `go/nested-switch` (off) |
| go:S1862 | `go/repeated-condition` |
| go:S1871 | `go/duplicate-branch` |
| go:S1940 | `go/inverted-boolean-check` |
| go:S2053 | `go/weak-password-hashing` |
| go:S2068 | `go/hardcoded-credential` |
| gosecurity:S2076 | `go/command-injection` |
| go:S2077 | `go/sql-injection` |
| gosecurity:S2083 | `go/path-traversal` |
| gosecurity:S2091 | `go/xpath-injection` |
| go:S2092 | `go/insecure-cookie` |
| go:S2245 | `go/insecure-random` |
| go:S2612 | `go/world-accessible-file` |
| go:S2757 | `go/reversed-operator` |
| go:S3329 | `go/predictable-iv` |
| go:S3330 | `go/insecure-cookie` |
| gosecurity:S3649 | `go/sql-injection` |
| go:S3776 | `go/cognitive-complexity` (off) |
| go:S3923 | `go/same-branches` |
| go:S4036 | `go/command-from-path` (off) |
| go:S4144 | `go/identical-functions` |
| go:S4423 | `go/weak-tls-protocol` |
| go:S4426 | `go/weak-crypto-key` |
| go:S4507 | `go/debug-in-production` |
| go:S4663 | `go/empty-comment` |
| go:S4790 | `go/weak-hash` |
| go:S4830 | `go/tls-validation-disabled` |
| gosecurity:S5135 | `go/unsafe-deserialization` |
| gosecurity:S5144 | `go/server-side-request-forgery` |
| gosecurity:S5145 | `go/log-injection` |
| gosecurity:S5146 | `go/open-redirect` |
| go:S5332 | `go/cleartext-protocol` |
| go:S5344 | `go/weak-password-hashing` |
| go:S5443 | `go/public-writable-directory` |
| go:S5445 | `go/insecure-temp-file` |
| go:S5527 | `go/tls-validation-disabled` |
| go:S5542 | `go/weak-cipher` |
| go:S5547 | `go/weak-cipher` |
| go:S5659 | `go/jwt-validation-disabled` |
| gosecurity:S6096 | `go/zip-slip` |
| gosecurity:S6173 | `go/reflection-injection` |
| gosecurity:S6350 | `go/argument-injection` |
| go:S6418 | `go/hardcoded-credential` |
| go:S6437 | `go/hardcoded-credential` |
| gosecurity:S6547 | `go/environment-from-request` |
| gosecurity:S6549 | `go/path-traversal` |
| gosecurity:S6776 | `go/stack-trace-disclosed` |
| go:S8159 | `go/separate-imports` (off) |
| go:S8166 | `go/fatal-in-goroutine` |
| go:S8168 | `go/transaction-without-rollback` |
| go:S8174 | `go/unnecessary-semicolon` |
| go:S8184 | `go/blank-import-without-comment` |
| go:S8188 | `go/cancel-not-deferred` |
| go:S8193 | `go/narrow-if-variable` (off) |
| go:S8196 | `go/interface-naming` (off) |
| go:S8197 | `go/bytes-compare-equality` |
| go:S8205 | `go/anonymous-struct` (off) |
| go:S8206 | `go/interface-data` |
| go:S8208 | `go/response-body-not-closed` |
| go:S8209 | `go/ungrouped-parameters` (off) |
| go:S8213 | `go/duplicate-import` |
| go:S8239 | `go/context-ignored` |
| go:S8242 | `go/context-in-struct` |
| go:S8259 | `go/busy-wait` |
| go:S8261 | `go/check-then-create-file` |

## Left out

10 rules, each for one of these reasons.

| Reason | SonarQube |
| --- | --- |
| Reported by the compiler, or when the file is read | go:S2260, go:S8210 |
| Finds what differs from an architecture that the project has first described; there is nothing to find without that | goarchitecture:S7788, goarchitecture:S7789, goarchitecture:S8134, goarchitecture:S8464, goarchitecture:S8483, goarchitecture:S8484, goarchitecture:S8487, goarchitecture:S9463 |
