using Lydius.Plugins;

[assembly: LydiusPlugin(
    "lydius.typescript",
    "TypeScript and JavaScript rules",
    "tree-sitter-based security and quality checks for TypeScript and JavaScript (also JSX and TSX): code, command, SQL and NoSQL injection, cross-site scripting, open redirects, SSRF, path traversal, prototype pollution, ReDoS, weak ciphers, hashes and randomness, disabled TLS and JWT validation, insecure cookies, hard-coded credentials, swallowed errors, and var/let declarations that could be const.")]
