# Lydius.Analyzers.Java

The tree-sitter host for Java rules (ADR 0073). `JavaAnalyzer` parses each `.java` file of the workspace (skipping
generated files: `@Generated`, "DO NOT EDIT" headers) and runs the `IJavaRule`s it is given; the rules
come from plugins (ADR 0040), the built-in ones from `src/Lydius.Rules.Java`.

Rules see `JavaSyntaxTree` and `JavaNode`, not the tree-sitter binding. Node kinds and field names are the
[java](https://github.com/tree-sitter/tree-sitter-java) grammar's. There is no classpath: `JavaSyntaxTree.IsType`
decides what a type name refers to from the file's package and imports (by name, by package and `java.lang`), and
`JavaSyntaxTree.StaticImport` what a statically imported method is.

Only the tree-sitter runtime and the grammars Lydius uses ship with the CLI: see `build/TreeSitter.targets`.
