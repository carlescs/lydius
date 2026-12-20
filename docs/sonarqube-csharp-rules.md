# SonarQube C# rules and Lydius

How Lydius's built-in C# rules (`lydius.csharp`) line up with SonarQube's C# analyzer (SonarAnalyzer.CSharp 10.38,
December 2026), so the gaps are easy to see. The comparison covers SonarQube's **bug** and **vulnerability / security
hotspot** rules; its code-smell rules are left for later (see the end). Rule keys link to SonarQube's descriptions at
`https://rules.sonarsource.com/csharp/RSPEC-<number>`.

Of SonarQube's 135 bug and vulnerability rules, Lydius covers 81 (60%). Most of the
remaining 54 need data flow Lydius's rules do not do yet, or target WCF, MEF, XAML, Blazor and EF Core
specifics. ADR 0076 records the batch of rules that closed most of the gap.

Lydius also has rules SonarQube's C# analyzer does not ship: taint-style checks (`csharp/path-traversal`, `csharp/ssrf`,
`csharp/open-redirect`, `csharp/xss`, `csharp/command-injection`, `csharp/code-injection`,
`csharp/unrestricted-file-upload`, which SonarQube runs in its commercial security engine), `csharp/missing-authorization`,
`csharp/unobserved-task`, `csharp/task-outlives-using`, `csharp/use-after-dispose` and the architecture rules.

## Bugs and vulnerabilities

| SonarQube | Lydius |
| --- | --- |
| S1048 | `csharp/finalizer-throws` |
| S1206 | `csharp/equals-without-gethashcode` |
| S1226 | — parameter, caught exception or foreach variable overwritten before it is read (needs data flow) |
| S1244 | `csharp/float-equality` |
| S1656 | `csharp/self-assignment` |
| S1751 | `csharp/single-iteration-loop` |
| S1764 | `csharp/identical-operands` |
| S1848 | — object created and dropped at once (partly `csharp/undisposed-local` for disposables) |
| S1862 | `csharp/duplicate-condition` |
| S2053 | `csharp/weak-password-hashing` |
| S2068 | `csharp/hardcoded-credential` |
| S2077 | `csharp/sql-injection` |
| S2092 | `csharp/insecure-cookie` |
| S2114 | `csharp/collection-passed-to-itself` |
| S2115 | `csharp/empty-database-password` |
| S2123 | `csharp/useless-increment` |
| S2183 | `csharp/shift-out-of-range` |
| S2184 | `csharp/integer-division-to-float` |
| S2190 | `csharp/infinite-recursion` |
| S2201 | `csharp/ignored-return-value` |
| S2222 | `csharp/unreleased-lock` |
| S2225 | `csharp/unexpected-null-return` |
| S2245 | `csharp/insecure-random` |
| S2251 | `csharp/broken-for-loop` |
| S2252 | `csharp/broken-for-loop` |
| S2257 | `csharp/custom-crypto` |
| S2259 | `csharp/null-dereference` |
| S2275 | `csharp/invalid-format-string` |
| S2328 | — `GetHashCode` using mutable fields |
| S2345 | `csharp/flags-enum-values` |
| S2445 | `csharp/unsafe-lock-object` |
| S2551 | `csharp/unsafe-lock-object`, `csharp/lock-on-this` |
| S2583 | — condition always true or false, so code is unreachable (needs data flow) |
| S2612 | `csharp/world-accessible-file` |
| S2674 | `csharp/unchecked-stream-read` |
| S2688 | `csharp/nan-comparison` |
| S2755 | `csharp/xxe` |
| S2757 | `csharp/reversed-operator` |
| S2761 | `csharp/doubled-prefix-operator` |
| S2857 | `csharp/sql-missing-whitespace` |
| S2930 | `csharp/undisposed-local` |
| S2931 | `csharp/undisposed-field` |
| S2934 | — property set on a `readonly` field of a generic type not constrained to classes |
| S2952 | `csharp/undisposed-field` |
| S2955 | — unconstrained generic value compared with `null` |
| S2995 | `csharp/value-type-reference-equals` |
| S2996 | `csharp/thread-static-misuse` |
| S2997 | `csharp/disposed-object-returned` |
| S3005 | `csharp/thread-static-misuse` |
| S3168 | `csharp/async-void` |
| S3172 | — delegates subtracted |
| S3244 | `csharp/anonymous-unsubscribe` |
| S3249 | — `base.GetHashCode`/`base.Equals` in a class that derives straight from `object` |
| S3263 | — static fields initialized from later static fields |
| S3329 | `csharp/predictable-iv` |
| S3330 | `csharp/insecure-cookie` |
| S3343 | `csharp/caller-info-order` |
| S3346 | `csharp/debug-assert-side-effect` |
| S3363 | — `DateTime` used as a primary key |
| S3397 | — `base.Equals` used for reference equality when the base is not `object` |
| S3449 | — right operand of a shift that is not an integer (`dynamic`) |
| S3453 | — class with only private constructors and no static members |
| S3456 | — redundant `ToCharArray()`/`ToArray()` before iterating |
| S3464 | — recursive type inheritance (a compiler error in most cases) |
| S3466 | — optional parameters not passed on to `base` calls |
| S3598 | — one-way WCF `OperationContract` that returns a value |
| S3603 | — `[Pure]` method that returns `void` |
| S3610 | — redundant comparison of a nullable value type |
| S3655 | — empty `Nullable<T>.Value` read (needs data flow) |
| S3869 | `csharp/dangerous-get-handle` |
| S3887 | — mutable, non-private `readonly` fields |
| S3889 | `csharp/thread-suspend-resume` |
| S3903 | `csharp/missing-namespace` |
| S3923 | `csharp/identical-branches` |
| S3926 | — `[OptionalField]` members without deserialization callbacks |
| S3927 | — serialization event handlers with the wrong signature |
| S3949 | — arithmetic that overflows (needs value tracking) |
| S3981 | `csharp/collection-size-check` |
| S3984 | `csharp/exception-not-thrown` |
| S4036 | — OS commands started without an absolute path |
| S4143 | `csharp/overwritten-element` |
| S4158 | — empty collection read or iterated (needs data flow) |
| S4159 | — MEF `[Export]` of an interface the class does not implement |
| S4210 | — Windows Forms entry point without `[STAThread]` |
| S4211 | — conflicting security transparency attributes |
| S4260 | — XAML `ConstructorArgument` naming a missing constructor parameter |
| S4275 | — getters and setters that use another field than their property's |
| S4277 | — MEF shared parts created with `new` |
| S4347 | — seeded secure random generators (BouncyCastle) |
| S4423 | `csharp/weak-tls-protocol` |
| S4426 | `csharp/weak-crypto-key` |
| S4428 | — `PartCreationPolicy` without `[Export]` |
| S4433 | `csharp/unauthenticated-ldap` |
| S4502 | `csharp/csrf-disabled` |
| S4507 | `csharp/sensitive-data-exposure` |
| S4583 | — `BeginInvoke` without `EndInvoke` |
| S4586 | `csharp/unexpected-null-return` |
| S4790 | `csharp/weak-hash` |
| S4830 | `csharp/tls-validation-disabled` |
| S5122 | `csharp/permissive-cors` |
| S5332 | `csharp/cleartext-protocol` |
| S5344 | `csharp/weak-password-hashing` |
| S5443 | — files in publicly writable folders such as `/tmp` (partly `csharp/insecure-temp-file`) |
| S5445 | `csharp/insecure-temp-file` |
| S5542 | `csharp/weak-cipher` |
| S5547 | `csharp/weak-cipher` |
| S5659 | `csharp/jwt-validation-disabled` |
| S5693 | `csharp/request-size-limit-disabled` |
| S5753 | `csharp/input-validation-disabled` |
| S5766 | — `[Serializable]` types that do not validate data when deserialized |
| S5773 | `csharp/binary-formatter`, `csharp/type-name-handling` |
| S5856 | `csharp/invalid-regex` |
| S6377 | — XML signatures validated insecurely |
| S6418 | the secrets plugin (`secret/*`) |
| S6444 | `csharp/regex-dos` (partly: only runtime or nested-quantifier patterns) |
| S6507 | `csharp/unsafe-lock-object` |
| S6640 | `csharp/unsafe-code` (off by default) |
| S6674 | — malformed logging message templates |
| S6677 | — duplicate placeholders in logging message templates |
| S6781 | `csharp/hardcoded-signing-key` |
| S6797 | — unsupported Blazor query parameter types |
| S6798 | — `[JSInvokable]` on non-public methods |
| S6800 | — Blazor parameter type not matching its route constraint |
| S6930 | — backslashes in route templates |
| S7039 | — permissive Content Security Policy |
| S7131 | — read lock released as a write lock, or the other way round |
| S7133 | `csharp/unreleased-lock` |
| S8717 | — several `[Key]` attributes instead of a composite key |
| S8718 | — EF Core default values evaluated on the client |
| S8733 | — EF Core queries with a Cartesian explosion |
| S8747 | — EF Core migrations that narrow columns |
| S8949 | — overload with a `CancellationToken` not used |
| S9023 | — EF Core `Include` dropped by reshaping the query |
| S9118 | — EF Core default values of the wrong type |
| S9426 | — cancellation token not passed to `await foreach` |

Rules SonarQube has deprecated (S3884, S4212, S5042 and others) are not listed.

## Code smells

SonarQube has 343 C# code-smell rules (naming, unused code, redundant syntax, design guidelines and the like). Lydius
classifies code smells with `IsCodeSmell = true` so they can be listed and gated apart from code issues (`CodeSmells`
quality gate category). Covered rules include:

| SonarQube | Lydius |
| --- | --- |
| S107 | `csharp/too-many-parameters` |
| S1066 | `csharp/collapsible-if` |
| S1116 | `csharp/empty-statement` |
| S1118 | `csharp/utility-class-constructor` |
| S1125 | `csharp/redundant-boolean-literal` |
| S1134, S1135 | `csharp/todo-comment` |
| S1186 | `csharp/empty-method` |
| S1200 | `csharp/high-coupling` |
| S1541 | `csharp/cyclomatic-complexity` |
| S1940 | `csharp/inverted-boolean-check` |
| S2486, S108 | `csharp/empty-catch` |
| S2737 | `csharp/useless-catch` |
| S3052 | `csharp/default-field-initializer` |
| S3265 | `csharp/non-flags-enum-bitwise` |
| S3358 | `csharp/nested-ternary` |
| S3442 | `csharp/abstract-public-constructor` |
| S3626 | `csharp/redundant-jump` |
| S3776 | `csharp/cognitive-complexity` |
| S4462 | `csharp/sync-over-async` |
| S6966 | `csharp/prefer-async` |
