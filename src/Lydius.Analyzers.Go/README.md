# Lydius.Analyzers.Go

The tree-sitter host for Go rules (ADR 0088). `GoAnalyzer` parses each `.go` file of the workspace and runs the
`IGoRule`s it is given; the rules come from plugins (ADR 0040), the built-in ones from `src/Lydius.Rules.Go`. It skips
generated files ("Code generated … DO NOT EDIT.") and leaves out `vendor/`; rules whose `IncludesTests` is false do not
run on `_test.go` files.

Rules see `GoSyntaxTree` and `GoNode`, not the tree-sitter binding. Node kinds and field names are the
[go](https://github.com/tree-sitter/tree-sitter-go) grammar's. There is no module cache and there are no types:
`GoSyntaxTree.Resolve` tells what a qualified name refers to from the file's imports (`md5.New` is `crypto/md5.New`),
and knows when a variable hides the package.

Only the tree-sitter runtime and the grammars Lydius uses ship with the CLI: see `build/TreeSitter.targets`.
