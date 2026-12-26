# Lydius.Rules.Go

The first-party Go rule plugin (`lydius.go`, ADR 0040, ADR 0088). Each rule is a class implementing `IGoRule`, most of
them through `GoNodeRule`, with a `[LydiusRule]` attribute; the CLI loads the plugin from `plugins/Lydius.Rules.Go/` and
runs the rules with `GoAnalyzer`. Rules are syntactic (tree-sitter): they find functions and types with
`GoSyntaxTree.Resolve`, which reads the file's imports, never a binding. Ask the helpers first: `G` (syntax), `Strings`
(text built at run time), `RequestData` (values from a request), `Commands`, `Bytes` and `TempFiles`.

Add a rule by adding a class here, with positive and near-miss cases in `tests/Lydius.Rules.Go.Tests` and its id in the
`PluginTests` snapshot, and check it for false positives against third-party sources (the Go standard library and a few
large modules). `docs/sonarqube-go-rules.md` maps SonarQube's rules to these.

| Rule | Severity | Finds |
| --- | --- | --- |
| `go/sql-injection` | High | SQL built with concatenation or fmt.Sprintf from values that are not constants, given to database/sql, sqlx, pgx or gorm. |
| `go/command-injection` | High | exec.Command with a shell and a command built from values that are not constants, or with a program that the request names. |
| `go/argument-injection` | Medium | exec.Command with an argument from the request that can start with a dash and so become an option. |
| `go/path-traversal` | High | Files opened, listed, written or removed at a path that holds text from the request. |
| `go/xpath-injection` | High | XPath expressions built from values that are not constants, given to antchfx's xpath, xmlquery or htmlquery. |
| `go/unsafe-deserialization` | Medium | encoding/gob reading a request: the package is not hardened against data that an attacker writes. |
| `go/server-side-request-forgery` | High | HTTP requests and connections of the server to an address that the request names. |
| `go/log-injection` | Low | Text from the request written to a log of lines with log or logrus, where a line break forges an entry. |
| `go/open-redirect` | Medium | Redirects to an address that the request names. |
| `go/zip-slip` | High | Names of entries in a zip or tar archive joined to a path without checking that they stay in the folder. |
| `go/reflection-injection` | High | reflect's MethodByName and FieldByName, and symbols of plugins, with a name from the request. |
| `go/environment-from-request` | Medium | os.Setenv and exec.Cmd's Env with text from the request, which can change how programs load and run. |
| `go/stack-trace-disclosed` | Low | debug.Stack, or an error with %+v, written to an HTTP response. |
| `go/weak-password-hashing` | High | Passwords kept with a fast hash, with a low cost for bcrypt, scrypt or PBKDF2, or with a salt that is always the same. |
| `go/hardcoded-credential` | High | String literals in password, secret or token variables, fields and constants, as the password of SetBasicAuth, as the key of a JWT or an HMAC, and in connection strings. |
| `go/insecure-cookie` | Medium | http.Cookie, gorilla sessions and gin's SetCookie without Secure or HttpOnly. |
| `go/insecure-random` | Medium | math/rand used to make tokens, passwords, keys, salts or codes. |
| `go/world-accessible-file` | Medium | Files and folders made or changed with write permission for every user (0666, 0777). |
| `go/predictable-iv` | High | CBC, CTR, CFB, OFB and GCM with an IV or nonce that is constant, empty or never filled. |
| `go/command-from-path` | Low, off | exec.Command with a program without its folder, which runs the first one that PATH finds. |
| `go/weak-tls-protocol` | High | tls.Config that allows SSL 3.0, TLS 1.0 or TLS 1.1. |
| `go/weak-crypto-key` | High | RSA keys under 2048 bits, and DSA keys of 1024 bits. |
| `go/debug-in-production` | Medium | net/http/pprof imported, and gin, echo, fiber or beego set to debug mode. |
| `go/weak-hash` | Medium | MD4, MD5, SHA-1 and RIPEMD-160. |
| `go/tls-validation-disabled` | High | tls.Config with InsecureSkipVerify, and SSH clients that accept any host key. |
| `go/cleartext-protocol` | Medium | Requests and connections to http, ftp, telnet or ldap addresses, and gRPC without TLS. |
| `go/public-writable-directory` | Low | Files at a fixed path in /tmp, /var/tmp or /dev/shm, where every user can write. |
| `go/insecure-temp-file` | Medium | Files created in the shared temporary folder under a fixed name, instead of with os.CreateTemp. |
| `go/weak-cipher` | High | DES, triple DES, RC4, Blowfish, CAST5, TEA and XTEA, AES block by block (ECB), and RSA with PKCS #1 v1.5 padding. |
| `go/jwt-validation-disabled` | High | JWTs signed with none, accepted without a signature, or read with ParseUnverified. |
| `go/hardcoded-ip` | Low | IP addresses written in the code. |
| `go/check-then-create-file` | Low | os.Stat to see that a file is missing and then creating it: another process can create it in between. |
| `go/fatal-in-goroutine` | Medium | t.Fatal, t.FailNow and t.Skip in a goroutine: they end that goroutine, not the test. |
| `go/transaction-without-rollback` | Medium | Database transactions that the function commits and never rolls back, so an early return keeps the connection. |
| `go/cancel-not-deferred` | Medium | The cancel function of context.WithCancel, WithTimeout and WithDeadline dropped, or called without defer, so a return or panic before it leaks the context. |
| `go/context-ignored` | Low | context.Background or context.TODO in a function that is given a context, so cancelling the call does not reach what it starts. |
| `go/context-in-struct` | Info | Fields of type context.Context: each call should bring its own. |
| `go/busy-wait` | Medium | Loops that only ask again until something changes, and keep a processor busy. |
| `go/response-body-not-closed` | Medium | Responses of net/http whose body the function never closes, so their connections are not used again. |
| `go/interface-data` | Medium | InterfaceData of reflect.Value, which is deprecated and gives words that mean nothing. |
| `go/bytes-compare-equality` | Info | bytes.Compare(a, b) == 0, which bytes.Equal says shorter and faster. |
| `go/blank-import-without-comment` | Info | Imports for their side effects only (_ "pkg") without a comment, in a package that is not a program. |
| `go/narrow-if-variable` | Info, off | if x := f(); x { … } where only the condition uses x. |
| `go/interface-naming` | Info, off | Interfaces with one method whose name does not end in -er, as io.Reader does. |
| `go/anonymous-struct` | Info, off | Struct types without a name nested in another type, which nothing else can name. |
| `go/ungrouped-parameters` | Info, off | Parameters next to each other that each write the same type: (a int, b int). |
| `go/separate-imports` | Info, off | Imports written one by one instead of in one import block. |
| `go/duplicate-import` | Low | The same package imported again under another name, and names that repeat the package's own. |
| `go/unnecessary-semicolon` | Info | Semicolons at the end of a line, which Go adds itself. |
| `go/several-statements-per-line` | Info, off | Statements that follow another on the same line. |
| `go/function-naming` | Low, off | Functions and methods with an underscore in their name. |
| `go/variable-naming` | Low, off | Variables and parameters with an underscore in their name. |
| `go/line-too-long` | Info, off | Lines with more characters than the maximum. |
| `go/file-too-long` | Low, off | Files with more lines than the maximum. |
| `go/too-many-parameters` | Low, off | Functions with more parameters than the maximum. |
| `go/function-too-long` | Low, off | Functions with more lines than the maximum. |
| `go/empty-block` | Low | if, else and case branches with nothing in them, not even a comment. |
| `go/empty-function` | Low | Functions with nothing in them, not even a comment. |
| `go/else-if-without-else` | Info, off | Chains of else if that do not say what happens otherwise. |
| `go/switch-without-default` | Low, off | switch statements that do not say what happens with other values. |
| `go/deep-nesting` | Low, off | if, for, switch and select nested deeper than the maximum. |
| `go/shadowed-builtin` | Low | Variables, parameters, functions and types called like a built-in (len, copy, error, string), which hides it. |
| `go/complex-condition` | Low, off | Expressions with more && and \|\| than the maximum. |
| `go/redundant-parentheses` | Info | Double parentheses, and parentheses around a whole condition, value or result. |
| `go/empty-statement` | Low | Semicolons with no statement before them. |
| `go/redundant-boolean-literal` | Info | Comparisons with true and false, and !true. |
| `go/todo-comment` | Info, off | Comments with TODO or FIXME. |
| `go/constant-condition` | Medium | if true and if false, often left from trying something out. |
| `go/long-switch-case` | Low, off | Cases with more lines than the maximum. |
| `go/duplicate-string-literal` | Low, off | The same string written more often than the maximum in a file. |
| `go/octal-literal` | Medium | Numbers with a leading zero, which Go reads as octal: 010 is 8. File modes such as 0644 are left out. |
| `go/missing-license-header` | Info, off | Files that do not start with a copyright or license comment. |
| `go/too-many-switch-cases` | Low, off | switch statements with more cases than the maximum. |
| `go/self-assignment` | Medium | Assignments of a variable or field to itself. |
| `go/unreachable-code` | Medium | Statements after return, break, continue, goto, panic or os.Exit in the same block. |
| `go/identical-operands` | Medium | Comparisons and calculations with the same expression on both sides. |
| `go/nested-switch` | Low, off | switch statements in a case of another. |
| `go/repeated-condition` | Medium | else if and case conditions that an earlier branch already tested, so the later one never runs. |
| `go/duplicate-branch` | Low | Branches of an if or switch that repeat an earlier branch of at least two lines. |
| `go/same-branches` | Medium | if … else and switch statements whose branches are all the same. |
| `go/inverted-boolean-check` | Info | !(a == b), which a != b says directly. |
| `go/reversed-operator` | High | x =+ 1, x =- 1 and x =! y, which assign instead of adding, subtracting or comparing. |
| `go/cognitive-complexity` | Low, off | Functions with a higher cognitive complexity than the maximum: branches and loops count, more when nested. |
| `go/identical-functions` | Low | Functions with the same parameters and body as an earlier one, of at least two statements. |
| `go/empty-comment` | Info | /* */ with nothing in it. |
