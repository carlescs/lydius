# Lydius.Rules.Java

The first-party Java rule plugin (`lydius.java`, ADR 0040, ADR 0073). Each rule is a class implementing `IJavaRule`
with a `[LydiusRule]` attribute; the CLI loads the plugin from `plugins/Lydius.Rules.Java/` and runs the rules with
`JavaAnalyzer`. Rules are syntactic (tree-sitter): they find types with `JavaSyntaxTree.IsType`, which reads the file's
package and imports, never a binding. Add a rule by adding a class here, with positive and near-miss cases in
`tests/Lydius.Rules.Java.Tests/RuleTests.cs` and its id in the `PluginTests` snapshot, and check it for false positives
against third-party sources (for example the `-sources.jar` of a few large libraries from Maven Central).

| Rule | Severity | Finds |
| --- | --- | --- |
| `java/sql-injection` | High | SQL built from runtime values (concatenation, `String.format`, `formatted`, `StringBuilder`) and run by JDBC (`executeQuery`, `prepareStatement`…), JPA, Hibernate or Spring's `JdbcTemplate` |
| `java/command-injection` | High | `Runtime.exec` and `ProcessBuilder` given a command line built at run time, or a shell (`sh -c`, `cmd /c`) with a script that is not a constant |
| `java/path-traversal` | High | Files opened, written, listed or deleted (`FileInputStream`, `Files.*`, `File.delete`, `FileSystemResource`…) with a path built from request data, unless the method normalizes it and checks it with `startsWith`, rejects `..` or matches the name |
| `java/ssrf` | High | `URL.openConnection`, `java.net.http`, `RestTemplate`, `WebClient`, `RestClient`, Apache `HttpGet`…, OkHttp and Jsoup requests whose URL comes from request data, unless it starts with a fixed host or the method checks it first |
| `java/weak-hash` | Medium | MD2, MD4, MD5 and SHA-1 in `MessageDigest.getInstance`, Commons Codec `DigestUtils` and Guava `Hashing` |
| `java/weak-cipher` | High (Medium for Triple DES, ECB and plain `"AES"`) | DES, RC2, RC4, Blowfish, Triple DES and ECB in `Cipher.getInstance` |
| `java/insecure-random` | Medium | `Math.random()`, `new Random()`, `ThreadLocalRandom` and `RandomStringUtils` making tokens, passwords, keys, salts or codes |
| `java/unsafe-deserialization` | High | `ObjectInputStream.readObject` without an `ObjectInputFilter`, `XMLDecoder`, XStream without allowed types, Jackson default typing, SnakeYAML `new Yaml().load` |
| `java/xxe` | High | XML parsers (`DocumentBuilderFactory`, `SAXParserFactory`, `XMLInputFactory`, `TransformerFactory`, `SchemaFactory`, `XMLReaderFactory`, dom4j, JDOM) used without turning off DTDs or external entities |
| `java/tls-validation-disabled` | High | Trust managers that accept any certificate, host name verifiers that accept any host, `NoopHostnameVerifier`, `TrustAllStrategy`, `InsecureTrustManagerFactory` |
| `java/hardcoded-credential` | High (Low for local connection strings) | String literals in password/secret/token variables, fields and setters, `DriverManager.getConnection` passwords and connection strings |
| `java/empty-catch` | Low | `catch` blocks with nothing in them, not even a comment, unless the exception is named `ignored`, `ignore`, `expected` or `_` |
