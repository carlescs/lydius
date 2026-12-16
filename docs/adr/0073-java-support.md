# 0073 — Java: tree-sitter rules and Maven/Gradle dependencies

Date: 2026-12-15
Status: Accepted (builds on ADR 0040 and ADR 0043; extends the SCA of M1)

## Context

Lydius analysed C#, TypeScript/JavaScript, HTML and CSS, and scanned NuGet and npm dependencies. Java is the next most
common language in the projects Lydius is meant for, and its two risks are the same as the others': unsafe code and
vulnerable libraries (Log4Shell, Spring4Shell).

## Decision

### Code rules

- **A tree-sitter host, like TypeScript.** `Lydius.Analyzers.Java` parses `.java` files with the tree-sitter Java
  grammar (`build/TreeSitter.targets` now keeps six grammars). It skips generated files (`@Generated`, "DO NOT EDIT"),
  honours `.gitignore`, `lydius:allow` and the size limit, and fingerprints with the rule, path, enclosing type and
  method, and the node's text. Running javac or a build to get a semantic model was rejected: the CLI must work in any
  CI job without a JDK or the project's classpath.
- **Types are resolved from the file alone.** `JavaSyntaxTree.IsType(node, "java.security.MessageDigest")` is true when
  the name is written in full, imported by name, under a wildcard import, in `java.lang` or in the file's own package,
  and false when an explicit import names another type of that simple name. Static imports are read too
  (`StaticImport`). This keeps rules from reporting a project's own `MessageDigest` or `Cipher` class.
- **Ten rules in `Lydius.Rules.Java`** (`lydius.java`): SQL and command injection, weak hashes and ciphers, insecure
  random values for secrets, unsafe deserialization, XXE, disabled TLS validation, hard-coded credentials and empty
  catches. Data flow stays local, as in TypeScript: a string's construction is followed through the method's locals
  (and fields for XML factories and `Random`), and a parser counts as hardened when the method, or the class for a
  field, sets one of the known features or an entity resolver. The rules were run on about 8,000 files of widely used
  libraries (Guava, Jackson, Netty, Tomcat, Hibernate, Commons, HttpClient) and tightened until what remained was
  real.

- **Request data** (added with `java/path-traversal` and `java/ssrf`, #149): a value comes from the request when it
  is read from a servlet request or Spring `WebRequest` declared as such (`getParameter`, `getHeader`,
  `getQueryString`, `getPathInfo`, `getRequestURI`…), or is a handler parameter bound by Spring (`@RequestParam`,
  `@PathVariable`, `@RequestHeader`, `@CookieValue`, `@RequestBody`…) or JAX-RS (`@QueryParam`, `@PathParam`…). A
  plain `String` parameter of a `@GetMapping`-style method counts too, since Spring binds it to the request parameter
  of that name. The value is followed through locals, concatenation, and calls known to keep it (`trim`,
  `Paths.get`, `resolve`, `new File`, `URI.create`, `String.format`); any other call ends the trail, because it may be
  the check (`FilenameUtils.getName`, `getFileName()`). As in TypeScript, a URL with a fixed scheme, host and slash in
  front of the value, or a URI template, is not SSRF.

### Dependencies

- **A third ecosystem, `Maven`** (OSV's name; stored as the next value of `Ecosystem`, so no migration). Package names
  are `groupId:artifactId`. Versions compare with Maven's own `ComparableVersion` rules (`MavenVersion`:
  qualifiers such as `alpha < beta < milestone < rc < snapshot < "" < sp`, padding, `-` and `.` lists), because
  Maven versions are not SemVer (`2.14.1`, `5.3.18.RELEASE`, `31.1-jre`). `EcosystemVersion` wraps one scheme or the
  other for the matcher.
- **What the CLI reads, best first:**
  - `dependency-tree.txt` next to a `pom.xml` (or in `target/`), the text output of `mvn dependency:tree
    -DoutputFile=dependency-tree.txt`: the resolved graph, direct and transitive, with paths.
  - otherwise the `pom.xml` itself: direct dependencies only, with properties and `dependencyManagement` from parent
    POMs inside the workspace. Version ranges, unresolved properties and BOM imports are skipped rather than guessed.
    Lydius never runs Maven, which would need a JDK, the network and the project's repositories.
  - `gradle.lockfile` (Gradle dependency locking): every resolved dependency; those named in `build.gradle(.kts)`
    are direct.
- **The worker syncs OSV's Maven export** by default, and package descriptions come from the POMs on Maven Central
  (`Lydius:PackageMetadata:MavenRepositoryUrl`).

## Consequences

- Java projects get code issues and advisories with no setup; projects that want transitive advisories from Maven add
  one `mvn dependency:tree` step before the scan, and Gradle projects turn on dependency locking.
- Rules see syntax only, so a value passed through another method or class is not followed; like the TypeScript rules
  they prefer missing a case to reporting a safe one.
- Not yet: Kotlin, Gradle without a lockfile, CycloneDX SBOMs, architecture metrics for Java, and more rules (open
  redirects, Spring security settings).
