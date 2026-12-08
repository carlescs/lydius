using Lydius.Plugins;

[assembly: LydiusPlugin(
    "lydius.typescript",
    "TypeScript and JavaScript rules",
    "tree-sitter-based security and quality checks for TypeScript and JavaScript (also JSX and TSX): code, command and SQL injection, cross-site scripting, path traversal, prototype pollution, ReDoS, weak hashes and randomness, disabled TLS validation, hard-coded credentials, and var/let declarations that could be const.")]
