using Lydius.Plugins;

[assembly: LydiusPlugin(
    "lydius.java",
    "Java rules",
    "tree-sitter-based security and quality checks for Java: SQL and command injection, unsafe deserialization, XML external entities, weak hashes, ciphers and randomness, disabled TLS validation, hard-coded credentials and swallowed exceptions.")]
