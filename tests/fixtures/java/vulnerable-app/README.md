# Java fixture

A small app with one problem per rule of the `lydius.java` plugin, used by `tests/Lydius.Analyzers.Java.Tests`. The
repository's own scan excludes `tests/fixtures/**`.

| File | Line | Rule | Severity |
| --- | --- | --- | --- |
| `src/main/java/com/example/shop/data/OrderRepository.java` | 10 | `java/hardcoded-credential` | High |
| `src/main/java/com/example/shop/data/OrderRepository.java` | 20 | `java/sql-injection` | High |
| `src/main/java/com/example/shop/data/OrderRepository.java` | 32 | `java/empty-catch` | Low |
| `src/main/java/com/example/shop/security/Tokens.java` | 17 | `java/insecure-random` | Medium |
| `src/main/java/com/example/shop/security/Tokens.java` | 27 | `java/weak-hash` | Medium |
| `src/main/java/com/example/shop/security/Tokens.java` | 35 | `java/weak-cipher` | High |
| `src/main/java/com/example/shop/security/Tokens.java` | 39 | `java/tls-validation-disabled` | High |
| `src/main/java/com/example/shop/web/FileController.java` | 17 | `java/path-traversal` | High |
| `src/main/java/com/example/shop/web/FileController.java` | 31 | `java/ssrf` | High |
| `src/main/java/com/example/shop/web/ReportController.java` | 11 | `java/command-injection` | High |
| `src/main/java/com/example/shop/web/ReportController.java` | 20 | `java/unsafe-deserialization` | High |
| `src/main/java/com/example/shop/web/ReportController.java` | 24 | `java/xxe` | High |

Not reported:

- `Tokens.java` line 49: allowed by the `lydius:allow` comment above it.
- `target/generated-sources/.../Generated.java`: generated (`@Generated`) files are skipped.
- The safe variants next to each problem: a `PreparedStatement` with a placeholder, a `ProcessBuilder` with separate
  arguments, a `DocumentBuilderFactory` with DTDs turned off, `SecureRandom` for the session id, SHA-256,
  `java.util.Random` for jitter, a download path checked with `normalize` and `startsWith`, and a request to a fixed
  host.
