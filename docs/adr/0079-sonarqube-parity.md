# 0079 — SonarQube's rules for every language

Status: accepted (extends ADR 0040, ADR 0069 and ADR 0076)

## Context

ADR 0076 covered most of SonarQube's bugs and vulnerabilities for C#. Its code smells, and its rules for JavaScript,
TypeScript, Java, HTML and CSS, were still missing: SonarQube has 1,947 rules for these languages, and Lydius had 181.

## Decision

- **Scope.** Lydius gets every rule that one file can decide and that helps more than a few projects: 1,282 new rules in
  the plugins that exist. Lydius now covers 1,598 of the 1,947. `docs/sonarqube-csharp-rules.md`,
  `-typescript-`, `-java-` and `-web-rules.md` list each SonarQube rule with its Lydius rule, or with the reason why it
  is left out: it needs data flow or types from other files; the compiler reports it; a formatter settles it; it only
  finds what a project has first described; or it is about one product (Android, the AWS SDK, Vue, JSP, WCF, MEF).
- **Narrow or not at all.** Where SonarQube uses types or data flow, the Lydius rule reports only what the file itself
  shows (a declaration, an import, a literal). It misses cases rather than report wrong ones. The JDK, Node.js or a
  type checker is not needed to scan.
- **Opinions are off.** Rules about style, names, sizes and newer syntax (302 of the 1,463 rules) have
  `EnabledByDefault = false`; bugs, security and clear smells are on. The CLI does not run rules that are off.
- **Own words.** SonarQube's rule texts and code are licensed; only its keys were used, as facts. Ids say what a rule
  finds, as before, and several keys can share one rule.
- **One walk per file.** With hundreds of rules, each walking the tree was too slow. Trees now keep their nodes by kind
  (`tree.Nodes(kinds)`, `SyntaxNodes.Of<T>`), and most rules derive from a base class that names the kinds it wants and
  checks one node (`CSharpNodeRule<T>`, `TypeScriptNodeRule`, `JavaNodeRule`, `CssNodeRule`, `HtmlElementRule`).
- **Shared knowledge in `Lydius.Core.Analysis`.** `RegexLint` finds mistakes in the regular expressions of all
  languages, and `Aria` knows the roles and attributes of WAI-ARIA for HTML and JSX.
- Each rule has positive and near-miss cases (`RuleTests.SonarQube.cs`), and was run on third-party code (commons-lang,
  Quartz, React Native, the npm packages of the web app, Bootstrap, Bulma, AdminLTE, Django's templates) and on Lydius itself, to find false
  positives.

## Consequences

- The first scan with the new CLI finds issues that were there before. They count as new, so a quality gate on new
  issues can fail once: scan the main branch first, or turn rules off in the project's Rules tab.
- Rules that need data flow stay future work, as do those that need to know the version of Java or C#.
- Rule catalogs for the languages are long; groups (ADR 0051) and the search of the Rules page are the way through.
