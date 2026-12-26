using Lydius.Plugins;

[assembly: LydiusPlugin(
    "lydius.go",
    "Go rules",
    "tree-sitter-based security and quality checks for Go: SQL, command and path injection, request forgery, weak cryptography, disabled TLS validation, hard-coded credentials, leaked contexts, transactions and response bodies, and bugs and code smells.")]
