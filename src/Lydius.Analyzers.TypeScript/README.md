# Lydius.Analyzers.TypeScript

The tree-sitter host for TypeScript and JavaScript rules (ADR 0043). `TypeScriptAnalyzer` parses each `.ts`, `.tsx`,
`.mts`, `.cts`, `.js`, `.jsx`, `.mjs` and `.cjs` file of the workspace (skipping declaration, minified, bundled and
generated files) and runs the `ITypeScriptRule`s it is given; the rules come from plugins (ADR 0040), the built-in
ones from `src/Lydius.Rules.TypeScript`.

Rules see `TsSyntaxTree` and `TsNode`, not the tree-sitter binding. Node kinds and field names are the
[typescript](https://github.com/tree-sitter/tree-sitter-typescript) and
[javascript](https://github.com/tree-sitter/tree-sitter-javascript) grammars'. `TsSyntaxTree.Resolve` finds what a
callee refers to through the file's imports and `require` calls.

Only the tree-sitter runtime and the three grammars Lydius uses ship with the CLI: see `build/TreeSitter.targets`.
