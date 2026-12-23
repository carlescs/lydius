# Lydius.Rules.TypeScript

The first-party TypeScript and JavaScript rule plugin (`lydius.typescript`, ADR 0040, ADR 0043). Each rule is a class
implementing `ITypeScriptRule` with a `[LydiusRule]` attribute; the CLI loads the plugin from
`plugins/Lydius.Rules.TypeScript/` and runs the rules with `TypeScriptAnalyzer`. Add a rule by adding a class here,
with positive and near-miss cases in `tests/Lydius.Rules.TypeScript.Tests/RuleTests.cs` and its id in the
`PluginTests` snapshot, and check it for false positives against third-party code by running the analyzer directly on `web/node_modules`
(scans never include `node_modules`).

| Rule | Severity | Finds |
| --- | --- | --- |
| `typescript/code-injection` | High | `eval` and `new Function` with code that is not a constant, string timers built at run time, Node's `vm` module |
| `typescript/command-injection` | High | Shell commands built from runtime values, run by `child_process` (`exec`, or `spawn`/`execFile` with `shell: true`), shelljs or execa |
| `typescript/xss` | High (Medium when the value's origin is unknown) | `innerHTML`, `outerHTML`, `insertAdjacentHTML`, `document.write`, `dangerouslySetInnerHTML`, `bypassSecurityTrust*` |
| `typescript/hardcoded-credential` | High (Low for local connection strings) | String literals in password/secret/token variables, properties, fields and object keys, and in connection strings |
| `typescript/sql-injection` | High | SQL built from runtime values and run by `query`, `execute`, `raw`, `prepare`, `$queryRawUnsafe`… (the string must read as SQL) |
| `typescript/path-traversal` | High | Paths holding request data passed to `fs`, `res.sendFile` or `res.download` |
| `typescript/weak-hash` | Medium | MD5, MD4 and SHA-1 in `createHash`, `createHmac` and `crypto.subtle.digest` |
| `typescript/insecure-random` | Medium | `Math.random()` making tokens, passwords, keys, salts or codes |
| `typescript/prototype-pollution` | High | Recursive merges that write every key of an object without skipping `__proto__`, `constructor` and `prototype` |
| `typescript/regex-dos` | Medium | Nested quantifiers such as `(a+)+`, and `new RegExp` built from parameters or request data without escaping |
| `typescript/tls-validation-disabled` | High | `rejectUnauthorized: false`, `strictSSL: false`, a `checkServerIdentity` accepting any host, `NODE_TLS_REJECT_UNAUTHORIZED = '0'` |
| `typescript/open-redirect` | Medium | `res.redirect`, `res.location` and `Location` headers whose URL comes from request data without a check |
| `typescript/ssrf` | High | `fetch`, `axios`, `got`, `superagent`, `needle` and `http(s)` requests whose URL comes from request data without a host check |
| `typescript/nosql-injection` | High | MongoDB and Mongoose filters holding request data as it arrived (`{"$ne": null}`), whole filters from the request, and `$where` built at run time |
| `typescript/insecure-cookie` | Medium | `httpOnly: false` or `secure: false` in `res.cookie`, `express-session` and `cookie-session`, and session or token cookies set without both flags |
| `typescript/jwt-validation-disabled` | High (Medium for `ignoreExpiration` and `decode`) | `jsonwebtoken` `verify` or `sign` with the `none` algorithm, `ignoreExpiration: true`, and `decode` in functions that never `verify` |
| `typescript/weak-cipher` | High (Medium for Triple DES and ECB) | DES, RC2, RC4, Blowfish, Triple DES and ECB in `createCipheriv`, and the removed `createCipher` |
| `typescript/empty-catch` | Low | `catch` blocks and `.catch(() => {})` handlers with nothing in them, not even a comment |
| `typescript/prefer-const` | Low | `var` or `let` declarations (including `for…of`/`for…in`) that are initialized and never reassigned |
| `typescript/no-explicit-any` | Low | Types written as `any` (annotations, `as any`, type arguments and parameters); not in `declare` blocks. `ignoreRestArgs` leaves `...args: any[]` alone |
| `typescript/jump-in-finally` | Medium | `return`, `throw`, `break` or `continue` in a `finally` block: it drops the exception, or the value, on its way out |
| `typescript/parameter-overwritten` | Low | Functions whose first statement gives a parameter a new value without reading it: what the caller passed is lost |
| `typescript/float-equality` | Low | Comparisons of a sum or product with a decimal fraction: `0.1 + 0.2 === 0.3` is false |
| `typescript/with-statement` | Medium | `with (object) { … }`: nobody can tell which names come from the object. Strict mode rejects it |
| `typescript/bitwise-condition` | Medium | `&` or `\|` between comparisons, where `&&` or `\|\|` was meant |
| `typescript/duplicate-member` | Medium | Object literals and classes that declare the same name twice: the last one wins in silence |
| `typescript/for-in-without-filter` | Low (off by default) | `for … in` loops that do not start with a check such as `Object.hasOwn`: they also visit what the prototype has |
| `typescript/self-assignment` | Medium | Assignments of a variable or property to itself |
| `typescript/single-iteration-loop` | Medium | Loops whose body always ends with `return`, `throw` or `break` |
| `typescript/unreachable-code` | Medium | Statements after `return`, `throw`, `break` or `continue` |
| `typescript/identical-operands` | Medium | Operators with the same expression left and right, such as `a === a` or `a && a` (`x !== x`, a test for `NaN`, has its own rule) |
| `typescript/dropped-object` | Low | `new Date();`, `new Map();`, `new Promise(…)`… as a statement for built-in types whose constructor does nothing else |
| `typescript/repeated-condition` | Medium | `else if` branches and `case` labels whose condition an earlier one already covers: they never run |
| `typescript/useless-increment` | Medium | `i = i++`, and `return i++` of a local variable: the new value is thrown away |
| `typescript/reserved-name-bound` | Medium | Variables, parameters and assignments that take the name `undefined`, `NaN`, `Infinity`, `eval` or `arguments` |
| `typescript/infinite-loop` | High | `while (true)` and `for (;;)` loops without `break`, `return`, `throw`, `await` or `yield` |
| `typescript/ignored-result` | Medium | Calls of string, array, `Math` and `Object` functions that change nothing, as statements of their own: `text.trim();` |
| `typescript/wrong-loop-direction` | High | `for (let i = 0; i < n; i--)`: the condition stays true |
| `typescript/null-dereference` | Medium | Members read where the condition just said the value is `null` or `undefined`: `a === null && a.b` |
| `typescript/builtin-overwritten` | High | Assignments to `Object`, `Array`, `JSON`, `Promise` and other globals |
| `typescript/parseint-without-radix` | Info (off by default) | `parseInt(text)`: a text that starts with `0x` is read as hexadecimal |
| `typescript/setter-returns-value` | Low | `set` accessors with `return value;`: nobody ever gets it |
| `typescript/nan-comparison` | High | `x === NaN` and similar: `NaN` is never equal to anything |
| `typescript/reversed-operator` | High | `a =+ 1` assigns 1: the operator is written the wrong way round |
| `typescript/sort-without-compare` | Medium | `sort()` without a compare function on an array of numbers: 10 comes before 9 |
| `typescript/new-on-function` | High | `new Symbol()`, `new BigInt()`, `new Math()`… throw a TypeError |
| `typescript/delete-on-variable` | Medium | `delete name;`: only properties can be deleted. Strict mode rejects it |
| `typescript/generator-without-yield` | Low | `function*` whose body never yields: callers get an iterator without elements |
| `typescript/several-values-in-case` | High | `case 1 \|\| 2:` only compares with the first value; `case 1, 2:` with the last |
| `typescript/foreach-result-used` | High | `const x = list.forEach(…)` and `return`ed chains such as `list.forEach(…).filter(…)`: `forEach` returns `undefined` |
| `typescript/in-on-primitive` | High | `'a' in 'text'` throws a TypeError |
| `typescript/template-in-plain-string` | Low | `'Hello ${name}'` in quotes is printed as it is |
| `typescript/callback-without-return` | High | Callbacks of `map`, `filter`, `find`, `some`, `every`, `reduce`, `sort` and `flatMap` with a body that never returns a value |
| `typescript/empty-destructuring` | Low | `const {} = a` and `function f({})`: usually a default value was meant |
| `typescript/negated-left-operand` | High | `!key in object` asks whether `false` is a key |
| `typescript/missing-super-call` | High | Constructors of classes with `extends` that never call `super()`: creating an object throws |
| `typescript/same-branches` | Medium | `if … else`, `? :` and `switch` with a default whose branches are all the same |
| `typescript/pointless-length-check` | Medium | `list.length >= 0` is always true, `list.length < 0` never |
| `typescript/error-not-thrown` | High | `new Error('…');` as a statement: `throw` was forgotten |
| `typescript/constructor-in-interface` | Medium | `constructor(): T` in an interface is a method of that name; `new(): T` in a class is one too |
| `typescript/invalid-typeof` | High | `typeof x === 'undefned'`, `'array'`, `'null'`…: never true |
| `typescript/element-overwritten` | Medium | The same index or key set by two statements in a row: the first value is lost |
| `typescript/empty-collection-read` | Medium | Local arrays, maps and sets that are read but that nothing ever fills |
| `typescript/accessor-of-another-field` | Medium | `get name()` that returns another field although `_name` exists: usually a copy that was not changed |
| `typescript/pointless-intersection` | Low | `T & any`, `T & null`…: the result is not a useful type |
| `typescript/then-property` | Medium | Objects, classes and exports with a member called `then`: `await` takes them for promises and calls it |
| `typescript/recursive-accessor` | High | Getters that read, and setters that write, the property they define: they never end |
| `typescript/function-reference-in-iterator` | Low | `map(parseInt)` and other built-ins with optional parameters passed as they are: they also get the index |
| `typescript/get-with-body` | High | `fetch` and `new Request` with `body` and no method, or `GET` or `HEAD`: they throw |
| `typescript/negated-equality-operand` | High | `!a === b` compares `false` or `true` with `b`; `a !== b` was meant |
| `typescript/reduce-without-start` | Low (off by default) | `list.reduce(callback)`: it throws when the list is empty |
| `typescript/optional-chain-then-use` | Medium | `(a?.b).c`, `new (a?.B)()`, `[...a?.b]` and `const { c } = a?.b`: they throw when the chain gives `undefined` |
| `typescript/imprecise-number` | Medium | Number literals with more digits than JavaScript keeps, such as `9007199254740993` |
| `typescript/promise-executor-async` | Medium | `new Promise(async …)`, and `async` callbacks of `forEach`, `filter`, `some`, `every` and `sort`: errors are lost, or the promise counts as true |
| `typescript/constant-binary-result` | Medium | Comparisons with a new object, array or function, and `??`, `\|\|` or `&&` after a value that is never (or always) missing |
| `typescript/literal-called` | High | `'text'(…)`, `1(…)` or `` 'a'`…` ``: usually a comma is missing |
| `typescript/statement-without-effect` | Medium | Expression statements without an assignment, call or other effect |
| `typescript/extra-arguments` | Medium | Calls of a function declared in the same file with more arguments than it takes: the rest are ignored |
| `typescript/unhandled-promise` | Medium | Calls of an `async` function of the same file inside another `async` function, without `await`, `return`, `void` or `catch`: its errors are lost |
| `typescript/world-accessible-file` | Medium | `chmod`, `mkdir` and `writeFile` with a mode that lets every user of the machine read and write, such as `0o777` |
| `typescript/xxe` | High | `libxmljs` parsers with `noent: true`: documents can read files of the server and call its network |
| `typescript/message-origin` | Medium | `postMessage(…, '*')`, and `message` listeners on `window` that never look at the event's `origin` |
| `typescript/command-from-path` | Low (off by default) | `spawn('git')` and similar without an absolute path: a folder early in `PATH` can supply another program |
| `typescript/weak-tls-version` | High | `minVersion`, `maxVersion` or `secureProtocol` set to SSL 3, TLS 1.0 or TLS 1.1 |
| `typescript/short-key` | High | RSA, DSA and Diffie-Hellman keys under 2048 bits, and elliptic curves under 224 |
| `typescript/csrf-disabled` | High | `csrf: false`, and csurf's `ignoreMethods` with methods that change data |
| `typescript/debug-in-production` | Low | Express's `errorhandler()` used without a check of the environment: it shows stack traces to visitors |
| `typescript/permissive-cors` | Medium | `Access-Control-Allow-Origin: *`, `cors()` without options, `origin: '*'` or `origin: true` |
| `typescript/window-open-opener` | Low | `window.open` of an external address without `noopener`: that page can send this one somewhere else |
| `typescript/template-escaping-disabled` | High | `autoescape: false` (Nunjucks), `noEscape: true` (Handlebars), `escapeHTML: false` and identity `escape` functions: values can add scripts to the page |
| `typescript/cleartext-url` | Low | Requests to `http://`, `ws://` and `ftp://` addresses other than local ones, and mail sent with `secure: false` |
| `typescript/public-writable-directory` | Low | Paths under `/tmp`, `/var/tmp` or `/dev/shm` in calls that write: other users of the machine can put a link or a file there first |
| `typescript/version-disclosed` | Info | Express apps that keep the `X-Powered-By` header: they neither use Helmet nor turn it off |
| `typescript/large-request-accepted` | Low | Body parsers and upload handlers (`express.json`, `multer`, `formidable`) with a limit above 100 MB, and `multer` without `limits` |
| `typescript/security-header-disabled` | Medium | Helmet options that turn off the content security policy, MIME sniffing protection, the referrer policy or strict transport security |
| `typescript/script-without-integrity` | Low | Script elements created with an external `src` and no `integrity`: whoever controls that server runs code in the page |
| `typescript/session-fixation` | Medium | Passport's `authenticate` followed by a handler of its own in a file that never calls `regenerate`: a session id planted before sign-in stays valid after it |
| `typescript/template-from-input` | High | Template engines (`pug`, `ejs`, `handlebars`, `nunjucks`, lodash's `template`…) that compile text built at run time: whoever controls part of it runs code on the server |
| `typescript/static-files-with-session` | Info | `express.static` registered after the session middleware: caches can keep a visitor's session cookie with a public file |
| `typescript/sanitizer-bypass` | High | DOMPurify options that let scripts through: `ADD_TAGS: ['script']`, event handlers in `ADD_ATTR`, `ALLOW_UNKNOWN_PROTOCOLS`, `SAFE_FOR_XML: false` |
| `typescript/hardcoded-ip` | Low | String literals that are an IPv4 address, other than loopback, unspecified, documentation and netmask addresses |
| `typescript/console-output` | Low (off by default) | `console.log`, `info`, `debug` and `dir` calls |
| `typescript/function-naming` | Low (off by default) | Functions and methods whose name has an underscore in the middle or starts with a capital letter (components and constructors are left out) |
| `typescript/type-naming` | Low (off by default) | Classes, interfaces, enums and type aliases whose name starts with a small letter or has an underscore |
| `typescript/variable-naming` | Low (off by default) | Variables and parameters with an underscore in the middle (constants in UPPER_CASE are left out) |
| `typescript/file-too-long` | Low (off by default) | Files with more lines than the maximum |
| `typescript/function-too-long` | Low (off by default) | Functions with more lines than the maximum (React components and test suites are left out) |
| `typescript/collapsible-if` | Low | An `if` without `else` whose only statement is another `if` without `else` |
| `typescript/complex-condition` | Low (off by default) | Expressions with more `&&`, `\|\|` and `? :` than the maximum |
| `typescript/unused-private-member` | Low | Private fields and methods (`private` or `#name`) that nothing in the class mentions (fields set by a call are left out: the call may be what matters) |
| `typescript/too-many-parameters` | Low | Functions with more parameters than the maximum (constructors whose parameters are injected are left out) |
| `typescript/empty-block` | Low | Blocks of `if`, `else`, loops, `try`, `finally` and `switch` without statements or a comment |
| `typescript/shadowed-variable` | Low (off by default) | Variables with the name of a variable or parameter of a function around them |
| `typescript/label` | Low | Labels on statements that are not loops or blocks, and on loops: jumps to them are hard to follow |
| `typescript/assignment-in-expression` | Low | Assignments in conditions, arguments and other expressions (`while ((m = next()))`, chained assignments and those in double parentheses are left out) |
| `typescript/boolean-literal-comparison` | Info | `a == true`, `!true`, `a && true`, `a ? true : false`… (`===` is left out, as it also tests the type) |
| `typescript/return-boolean-literal` | Info | `if (condition) return true; else return false;`: return the condition |
| `typescript/unused-import` | Low | Names imported that the file never mentions again |
| `typescript/todo-comment` | Info (off by default) | Comments that mark unfinished work |
| `typescript/unused-parameter` | Low | Last parameters of functions that are not exported, passed around or part of a class, which the body never reads (names that start with `_` are left out) |
| `typescript/empty-function` | Low (off by default) | Functions and methods without statements or a comment (constructors with parameter properties are left out) |
| `typescript/duplicate-string-literal` | Low (off by default) | String literals of ten characters or more written more often than the maximum in a file |
| `typescript/nested-block` | Low | Braces inside a block that belong to no statement and declare nothing |
| `typescript/missing-braces` | Low (off by default) | `if`, `else` and loops whose body is a statement without braces |
| `typescript/label-in-switch` | Medium | Labels in a `switch` that look like a case: `case` was forgotten |
| `typescript/commented-out-code` | Low | Line comments that hold a statement |
| `typescript/else-if-without-else` | Info (off by default) | `if … else if` chains that end without an `else` |
| `typescript/for-as-while` | Low | `for (; condition; )` is a `while` |
| `typescript/case-fallthrough` | Medium | `case` sections with statements that end without `break`, `return`, `throw` or `continue`, and without a comment about it |
| `typescript/small-switch` | Info (off by default) | `switch` statements with fewer than three cases: an `if` is shorter |
| `typescript/switch-without-default` | Low (off by default) | `switch` statements without a `default`: a new value is ignored in silence |
| `typescript/octal-literal` | Medium | `010` is 8, and `'\101'` is `A`; strict mode rejects both |
| `typescript/deep-nesting` | Low (off by default) | `if`, loops, `switch` and `try` nested deeper than the maximum |
| `typescript/loose-equality` | Low | `==` and `!=`, which convert their operands first (comparisons with `null`, which also match `undefined`, are left out) |
| `typescript/public-static-field-writable` | Low | `static` fields that are neither `readonly` nor private |
| `typescript/call-on-next-line` | Medium | Arguments or an index on the line after the function: without a semicolon, two statements become one |
| `typescript/too-many-switch-cases` | Low (off by default) | `switch` statements with more cases than the maximum |
| `typescript/unused-local` | Low | Variables and functions declared inside a function that nothing reads (names that start with `_` and destructured ones are left out) |
| `typescript/variable-returned-at-once` | Info (off by default) | Variables declared in one statement and returned or thrown in the next |
| `typescript/function-in-loop` | Low | Functions created in a loop that use a `var` or `let` which the loop changes: all of them see its last value |
| `typescript/multiline-string` | Low | Strings that go on in the next line with `\`: a space after it breaks them |
| `typescript/array-constructor` | Info | `new Array(a, b)` and `new Array()`: `new Array(3)` means something else |
| `typescript/wrapper-object` | Medium | `new String()`, `new Number()`, `new Boolean()`, and `String`, `Number`, `Boolean`, `Object`-like types in place of the primitive ones |
| `typescript/cyclomatic-complexity` | Low (off by default) | Functions with more independent paths than the maximum |
| `typescript/default-parameter-not-last` | Low | Parameters with a default value followed by one without: callers must pass `undefined` to get it |
| `typescript/nested-switch` | Low (off by default) | `switch` statements inside another `switch` |
| `typescript/overwritten-assignment` | Low | Variables assigned in one statement and again in the next, which does not read them |
| `typescript/duplicate-branch` | Low | Branches of an `if` chain or `case`s with the same body of two lines or more as the one before |
| `typescript/inverted-boolean-check` | Info | `!(a === b)`, which is `a !== b` |
| `typescript/for-counter-mismatch` | Medium | `for` loops whose step changes none of the variables in the condition |
| `typescript/deeply-nested-functions` | Low (off by default) | Functions inside more functions than the maximum (test suites are left out) |
| `typescript/empty-class` | Low (off by default) | Classes without members, base class or decorator |
| `typescript/wildcard-import` | Info (off by default) | `import * as name` and `export * from` |
| `typescript/swapped-arguments` | Medium | Calls of a function of the same file whose arguments carry the names of its parameters, but in another order |
| `typescript/loop-counter-changed` | Low | `for` loops whose body also assigns the counter |
| `typescript/setter-without-getter` | Low | `set` accessors without a `get` of the same name in the class or object |
| `typescript/object-constructor` | Info | `new Object()` instead of `{}` |
| `typescript/lowercase-constructor` | Low | `new name()`: names of constructors start with a capital letter |
| `typescript/misleading-indentation` | Medium | A statement indented like the body of the `if` or loop without braces before it, but that always runs |
| `typescript/arguments-callee` | Medium | `arguments.callee` and `arguments.caller`, which strict mode rejects |
| `typescript/index-of-positive` | Medium | `text.indexOf(x) > 0` misses a match at the very start |
| `typescript/useless-catch` | Low | `catch (error) { throw error; }` without anything else |
| `typescript/variable-redeclared` | Medium | `var` declarations and functions with the name of an earlier one in the same function |
| `typescript/delete-array-element` | Medium | `delete list[0]` leaves a hole and keeps the length |
| `typescript/field-could-be-readonly` | Low | Private fields that only their declaration or the constructor sets |
| `typescript/non-null-assertion` | Info (off by default) | `value!` tells the compiler to stop checking |
| `typescript/global-this` | Low | `this` outside of any function or class: `undefined` in modules, the global object in scripts |
| `typescript/inferrable-type` | Info (off by default) | `const a: number = 1`: the compiler knows |
| `typescript/nested-ternary` | Low | `a ? b : c ? d : e`, other than in JSX |
| `typescript/object-shorthand` | Info (off by default) | `{ a: a }` and `{ f: function () { … } }`, which have a shorter form |
| `typescript/no-var` | Low (off by default) | Variables declared with `var`, which are visible in the whole function and may be declared twice (typescript/prefer-const reports the ones that never change) |
| `typescript/string-concatenation` | Info (off by default) | `'Hello ' + name + '!'` instead of a template literal |
| `typescript/arguments-object` | Low | `arguments` in a function that could declare rest parameters |
| `typescript/invariant-return` | Medium | Functions with several `return`s of the same literal |
| `typescript/prototype-assignment` | Info (off by default) | `Name.prototype.method = function …` instead of a class |
| `typescript/require-import` | Low (off by default) | `require()` calls in files that also use `import` or `export` |
| `typescript/redundant-jump` | Info | `return;` as the last statement of a function and `continue;` as the last of a loop |
| `typescript/literal-thrown` | Medium | `throw 'text'` and `throw { … }`: there is no stack trace, and `error.message` is missing |
| `typescript/void-operator` | Info (off by default) | `void expression`, other than for promises left alone on purpose (`void f();` as a statement) |
| `typescript/inconsistent-return` | Low | Functions with both `return value;` and `return;` |
| `typescript/duplicate-import` | Low | Two `import` statements of the same kind from the same module |
| `typescript/joined-conditionals` | Medium | `} if (…)` on one line: an `else` may be missing |
| `typescript/empty-interface` | Low (off by default) | Interfaces without members that extend at most one other: they are the same type as `{}` or the one they extend |
| `typescript/unused-collection` | Low | Local arrays, maps and sets that code only adds to |
| `typescript/misleading-mutation` | Medium | `const b = a.sort()` and `reverse()`: `a` changes as well |
| `typescript/await-on-value` | Low | `await` before a literal, array, object, comparison or `new Map()` |
| `typescript/overloads-apart` | Info (off by default) | Overload signatures with other members between them |
| `typescript/angle-bracket-cast` | Info | `<Type>value`, which does not work in TSX files and looks like JSX; and assertions of object literals |
| `typescript/index-loop` | Info | `for (let i = 0; i < list.length; i++)` where the body only reads `list[i]` |
| `typescript/for-in-on-array` | Medium | `for … in` over an array gives its indexes as text, and any property added to it |
| `typescript/sparse-array` | Medium | `[1, , 2]`: a comma too many leaves an empty element |
| `typescript/identical-functions` | Low | Functions of three lines or more whose body and parameters are the same as an earlier one's |
| `typescript/module-keyword` | Info | `module Name { … }`, the old word for `namespace` |
| `typescript/this-alias` | Info | `const self = this;`: arrow functions keep `this` themselves |
| `typescript/await-returned` | Info (off by default) | `return await` outside of a `try`: returning the promise does the same |
| `typescript/default-case-in-the-middle` | Low | `default` that is neither the first nor the last case |
| `typescript/in-on-array` | Medium | `value in [ … ]` tests the indexes, not the elements |
| `typescript/duplicate-type-constituent` | Low | Unions and intersections with the same type twice, or with `any`, `unknown` or `never`, which swallow the others or add nothing |
| `typescript/long-union` | Info (off by default) | Inline unions with more types than the maximum (type aliases are left out) |
| `typescript/undefined-argument` | Info | `f(a, undefined)`: leaving it out says the same |
| `typescript/nested-template` | Low | Template literals with values inside the `${…}` of another |
| `typescript/promise-constructor-wrapper` | Info | `new Promise((resolve) => resolve(value))`, which `Promise.resolve(value)` does |
| `typescript/optional-undefined` | Info | `name?: T \| undefined`: `?` already allows it (unless `exactOptionalPropertyTypes` is on) |
| `typescript/regexp-constructor` | Info | `new RegExp('…')` with constant text: a literal needs no double backslashes and is checked when the file loads |
| `typescript/redundant-boolean-cast` | Info | `!!value` and `Boolean(value)` in a condition or after `!` |
| `typescript/computed-enum-member` | Low (off by default) | Enum members set by a call or variable (bit operations between literals are left out) |
| `typescript/starts-with` | Info | `text.indexOf('x') === 0`, `text[0] === 'x'`-like checks with `/^x/.test(text)`, and `text.lastIndexOf(…)`: `startsWith` and `endsWith` say it |
| `typescript/redundant-type-alias` | Info | `type Name = string;` for a built-in type |
| `typescript/this-return-type` | Info | Methods whose only results are `this` and whose return type names the class: in a derived class the type is wrong |
| `typescript/misleading-non-null` | Medium | `a! == b` looks like `a !== b`, and `a?.b!` hides that it may be missing |
| `typescript/pointless-type-constraint` | Info | `<T extends unknown>`: every type does |
| `typescript/mixed-enum` | Low | Enums where only some members have a value, or that mix texts and numbers (a value for the first one only is fine) |
| `typescript/duplicate-enum-value` | Medium | Enum members with the same literal |
| `typescript/optional-chain` | Info | `a && a.b`, which is `a?.b`, for conditions |
| `typescript/as-const` | Info | `'a' as 'a'` and `let x: 'a' = 'a'`, which `as const` says |
| `typescript/match-instead-of-exec` | Info (off by default) | `text.match(/…/)` without the `g` flag: `exec` does it a little faster |
| `typescript/function-type` | Info | `interface F { (a: string): void }`, which is a function type |
| `typescript/nullish-coalescing` | Info (off by default) | `a !== null && a !== undefined ? a : b` and `a != null ? a : b` |
| `typescript/constructor-returns-value` | Medium | `return value;` in a constructor: `new` gives that object instead |
| `typescript/useless-bind` | Info | `.bind(this)` on arrow functions, and on functions without `this` |
| `typescript/native-prototype-extended` | Medium | Assignments to `Array.prototype`, `String.prototype`… and `Object.defineProperty` on them: other code sees them too |
| `typescript/needless-ternary` | Info | `a ? true : false` and `a ? a : b` |
| `typescript/undefined-initializer` | Info | `let a = undefined;`: it already is |
| `typescript/useless-constructor` | Info | Empty constructors, and those that only pass their parameters to `super` |
| `typescript/useless-rename` | Info | `import { a as a }`, `export { a as a }` and `const { a: a } = b` |
| `typescript/has-own` | Info | `Object.prototype.hasOwnProperty.call(a, b)` and `a.hasOwnProperty(b)`, which an object can override |
| `typescript/proto-property` | Low | `object.__proto__`, an old way to reach the prototype |
| `typescript/lonely-if` | Info | `else { if (…) { … } }`, which is `else if` |
| `typescript/object-spread` | Info | `Object.assign({}, a)`, which is `{ ...a }` |
| `typescript/spread-instead-of-apply` | Info | `f.apply(null, list)`, which is `f(...list)` |
| `typescript/literal-rejected` | Medium | `Promise.reject('…')` and `reject('…')`: there is no stack trace |
| `typescript/useless-call` | Info | `f.call(undefined, a)` and `a.b.call(a, c)`, which are `f(a)` and `a.b(c)` |
| `typescript/self-comparison-for-nan` | Low | `x !== x`, a trick to find `NaN` |
| `typescript/declaration-in-case` | Low | `let`, `const`, `class` and functions directly in a `case`: every other case sees them, unset |
| `typescript/absolute-import` | Low | `import` and `require` of a path that starts with `/` |
| `typescript/mutable-export` | Low | `export let` and `export var`: importers see it change under them |
| `typescript/async-in-constructor` | Low | Promises started in a constructor with `.then(…)` or an `async` function called at once: nobody can wait for them |
| `typescript/async-without-await` | Info (off by default) | `async` functions without `await` |
| `typescript/comma-operator` | Low | `a, b` as an expression, other than in the head of a `for` |
| `typescript/increment-in-expression` | Info (off by default) | `++` and `--` in arguments or next to other operators |
| `typescript/inequality-in-for` | Low | `i !== n` with a step other than one: the loop runs past `n` when it is never hit exactly |
| `typescript/nested-promise` | Low | A `.then(…)` in the callback of another `.then(…)` whose result is returned: the chain can stay flat |
| `typescript/await-in-loop` | Info (off by default) | `await` in the body of a `for` loop: each round waits for the one before |
| `typescript/lodash-default-import` | Info (off by default) | `import _ from 'lodash'` brings all of it into the bundle |
| `typescript/memoize-key` | Medium | Lodash's `memoize` of a function with several parameters and no key function |
| `typescript/cognitive-complexity` | Low | Functions whose control flow is hard to read: cognitive complexity above the maximum (nested functions are measured on their own) |
| `typescript/exclusive-test` | High | `it.only`, `test.only`, `describe.only`, `fit` and `fdescribe`: every other test in the file is skipped |
| `typescript/skipped-test` | Low | `it.skip`, `xit`, `describe.skip` and `xdescribe` without a comment that says why |
| `typescript/assertion-on-itself` | Medium | `expect(a).toBe(a)` and `assert.equal(a, a)`: they always pass |
| `typescript/constant-assertion` | Low | `expect(true).toBe(true)` and other assertions whose result never changes |
| `typescript/test-without-assertion` | Low (off by default) | Tests that call nothing named like an assertion (`expect`, `assert`, `verify`, `should`…) |
| `typescript/incomplete-assertion` | Medium | `expect(value)` without a matcher, and matchers that are not called: `expect(value).toBeTruthy;` |
| `typescript/sleep-in-test` | Low | `cy.wait(1000)`, `page.waitForTimeout(…)`, `browser.sleep(…)` and `await new Promise((r) => setTimeout(r, 1000))` in tests |
| `typescript/test-file-without-tests` | Low | `describe` blocks with statements but no tests, not even in a loop or function they call |
| `typescript/swapped-assertion-arguments` | Low | `assert.equal(1, f())` and `expect(1).toBe(f())`: the failure message says it the wrong way round |
| `typescript/specific-assertion` | Info | `expect(a.length).toBe(1)`, `expect(a === b).toBe(true)`, `expect(a.includes(b)).toBe(true)`: another matcher shows the values when it fails |
| `typescript/any-error-expected` | Info (off by default) | `toThrow()` without the error or message expected |
| `typescript/test-retries` | Low (off by default) | `jest.retryTimes`, `this.retries(…)` and `retry:` options hide tests that sometimes fail |
| `typescript/code-after-done` | Medium | Statements after `done()` in a test: the test is over, and their failures are lost or blamed on another |
| `typescript/duplicate-test-title` | Low | Tests with the same title in the same suite |
| `typescript/empty-test-title` | Low | Tests and suites whose title is empty |
| `typescript/hook-after-tests` | Info | `beforeEach` and `beforeAll` after a test of the same suite: they also run for the tests above |
| `typescript/assertion-outside-test` | Medium | `expect(…)` directly in a `describe`: it runs while tests are collected, before any hook |
| `typescript/async-suite` | High | `describe('…', async () => …)`: tests declared after the first `await` are never registered |
| `typescript/unawaited-assertion` | High | `expect(promise).resolves…` and `.rejects…` without `await` or `return`: the test ends before they run |
| `typescript/debug-command-in-test` | Medium | `screen.debug()`, `cy.pause()`, `cy.debug()`, `page.pause()` and `browser.debug()` |
| `typescript/done-and-promise` | Medium | `async` tests and hooks that also take `done`: runners reject it, or end at whichever comes first |
| `typescript/interpolated-snapshot` | Low | ``toMatchInlineSnapshot(`…${value}…`)``: the runner cannot update it |
| `typescript/empty-test-data` | Medium | `it.each([])`: no test runs |
| `typescript/throwing-assertion-without-function` | High | `expect(f()).toThrow()` runs `f` before `expect` can catch the error; and `expect(async () => …).toThrow()` never sees it |
| `typescript/duplicate-test-case` | Low | `it.each` with the same data twice |
| `typescript/mock-inside-function` | Medium | `vi.mock` and `jest.mock` in a test or hook: they are moved to the top of the file, whatever stands around them |
| `typescript/network-idle-wait` | Low | Playwright and Puppeteer waits for `networkidle`: polling and analytics keep the network busy, or it is idle too early |
| `typescript/forced-interaction` | Low | `click({ force: true })` in Playwright and Cypress tests: it works on elements a user cannot reach |
| `typescript/combined-assertion` | Info (off by default) | `expect(a && b).toBe(true)`: a failure does not say which one it was |
| `typescript/act-around-testing-library` | Info | `act(() => { render(…) })`, `fireEvent` and `userEvent` in `act`: they already do it |
| `typescript/global-regex-in-query` | Medium | `getByText(/a/g)`: a regex with `g` goes on from its last match, so every other call fails |
| `typescript/side-effect-in-wait-for` | Medium | Clicks, typing and snapshots in the callback of `waitFor`: it may run many times |
| `typescript/promise-to-fire-event` | High | `fireEvent.click(screen.findBy…())` without `await`: the event has no element |
| `typescript/unawaited-query` | High | `findBy…`, `waitFor` and `userEvent` calls as statements, without `await` |
| `typescript/awaited-synchronous-query` | Info | `await screen.getBy…()`: it answers at once, or throws. `findBy…` waits |
| `typescript/wait-for-removed-getter` | Medium | `waitFor(() => expect(getBy…).not.toBeInTheDocument())`: `getBy…` throws once the element is gone |
| `typescript/get-by-in-wait-for` | Info | `await waitFor(() => screen.getBy…())`, which is `await screen.findBy…()` |
| `typescript/cypress-non-retryable` | Info (off by default) | `cy.get(…).then(($e) => { expect($e)… })`: `then` runs once, `should` until it passes |
| `typescript/render-without-result` | High | `render()` methods of React components without a `return` |
| `typescript/comment-in-jsx-text` | Medium | `// …` and `/* … */` between JSX tags: they appear on the page |
| `typescript/number-rendered-by-condition` | Medium | `{list.length && <List />}`: when the list is empty, React shows `0` |
| `typescript/conditional-hook` | High | React hooks (`useState`, `useEffect`…) in an `if`, a loop, a nested function or after an early `return`: React tells them apart by their order |
| `typescript/state-set-while-rendering` | High | A `useState` setter called directly in the body of the component: it renders again without end |
| `typescript/state-set-to-itself` | Medium | `setCount(count)`: nothing changes, and nothing renders |
| `typescript/missing-key` | Medium | Elements returned by `map` without a `key`: React cannot tell which one changed |
| `typescript/nested-component` | Medium | Components created in the body of another: each render makes a new type, and its state is lost |
| `typescript/index-as-key` | Low | `key={index}`: when the list is sorted or filtered, React mixes up its elements |
| `typescript/function-in-jsx-prop` | Info (off by default) | Arrow functions and `.bind()` in the props of components (HTML elements are left out) |
| `typescript/unstable-context-value` | Medium | `<Context.Provider value={{ … }}>`: everything that uses the context renders again each time |
| `typescript/state-mutated` | High | `this.state.x = …` outside of the constructor: React does not render again |
| `typescript/unknown-jsx-attribute` | Low | `class`, `for`, `onclick`, `tabindex`… on HTML elements in React files |
| `typescript/children-prop` | Info | `<A children={…} />` instead of nesting them |
| `typescript/useless-fragment` | Info | `<><A /></>`: the fragment adds nothing |
| `typescript/render-result-used` | Low | `const app = ReactDOM.render(…)`: newer versions return nothing |
| `typescript/state-naming` | Info | `useState` results not taken apart as `[value, setValue]` |
| `typescript/state-from-previous-state` | Medium | `this.setState({ n: this.state.n + 1 })`: React joins updates, and the old value may be out of date |
| `typescript/this-in-function-component` | High | `this.props` and `this.state` in a component that is a function: `this` is `undefined` |
| `typescript/writable-props` | Info (off by default) | Components whose props type is an inline object with members that are not `readonly` |
| `typescript/children-with-inner-html` | High | Elements with both `dangerouslySetInnerHTML` and children: React throws |
| `typescript/should-update-in-pure-component` | Low | `shouldComponentUpdate` in classes that extend `PureComponent`, which already has one |
| `typescript/component-naming` | Info | `<my_Widget />` and `<My_Widget />`: components are written `MyWidget` |
| `typescript/old-react-api` | Low | `findDOMNode`, `isMounted`, string refs, `componentWillMount`, `componentWillReceiveProps`, `componentWillUpdate`, `ReactDOM.render`, `hydrate` and `unmountComponentAtNode` |
| `typescript/debounce-while-rendering` | Medium | Lodash's `debounce` and `throttle` called directly in a component: each render starts a new wait |
| `typescript/empty-lifecycle-method` | Info | `ngOnInit() {}` and other hooks without statements |
| `typescript/missing-lifecycle-interface` | Info | Angular classes with `ngOnInit`, `ngOnDestroy`… that do not say `implements OnInit`: a typing mistake goes unnoticed |
| `typescript/not-standalone` | Low (off by default) | `standalone: false` in components, directives and pipes |
| `typescript/aliased-binding` | Info | `@Input('other')`, `@Output('other')` and `alias:` options |
| `typescript/bindings-in-metadata` | Info | `inputs: […]` and `outputs: […]` in `@Component` and `@Directive` |
| `typescript/output-naming` | Low | Outputs called `click`, `change`, `input`…, for which handlers run twice, or starting with `on` |
| `typescript/pipe-without-interface` | Low | `@Pipe` classes that do not implement `PipeTransform`: a wrong `transform` is only noticed at run time |
| `typescript/invalid-regex` | High | Constant patterns of `new RegExp('…')` with a syntax error: the call throws |
| `typescript/empty-regex-class` | Medium | `[]` matches nothing, so the regex never does |
| `typescript/regex-matches-nothing-repeated` | Medium | `(a*)*` and `(a\|b?)+`: the repeated part can match the empty text |
| `typescript/complex-regex` | Low (off by default) | Regexes with a higher complexity (alternatives, quantifiers, classes and lookarounds, more when nested) than the maximum |
| `typescript/mixed-regex-anchors` | Medium | `^a\|b\|c$` matches texts that start with `a`, contain `b` or end with `c`; `^(?:a\|b\|c)$` was probably meant |
| `typescript/unused-regex-group-name` | Info | Regexes with named groups in files that read the groups by number, and never mention the name |
| `typescript/unicode-regex-without-flag` | Medium | `\p{…}` and `\u{…}` without the `u` or `v` flag: `\p` is then the letter p |
| `typescript/combined-character-in-class` | Medium | Emoji with a skin tone, flags and letters with a combining accent in `[…]`: the class matches each part on its own |
| `typescript/duplicate-in-regex-class` | Low | Classes that name a character twice, or one that a range or `\w`, `\d`, `\s` of the class already covers |
| `typescript/useless-lazy-quantifier` | Low | `/a+?/` at the end of a regex: it always stops as early as it can |
| `typescript/regex-single-character-alternatives` | Info | `a\|b\|c`, which `[abc]` does faster |
| `typescript/empty-regex-alternative` | Medium | `(a\|\|b)` and `(a\|)`: one `\|` too many matches anything |
| `typescript/control-character-in-regex` | Low | `\x00` to `\x1f` in a regex, usually a mistyped escape |
| `typescript/repeated-spaces-in-regex` | Info | Two or more spaces in a row: readers cannot count them |
| `typescript/replacement-group-missing` | Medium | `$2` or `$<name>` in the replacement text of a regex without that group |
| `typescript/empty-regex-group` | Low | `()` matches nothing: a parenthesis was not escaped |
| `typescript/global-regex-state` | Medium | `test` on a constant with the `g` flag: it goes on from its last match, so the answer changes from call to call; and `exec` on a `/g` literal in a loop, which never ends |
| `typescript/verbose-regex` | Info | `[0-9]`, `[A-Za-z0-9_]`, `{0,1}`, `{1,}` and `{0,}`, which are `\d`, `\w`, `?`, `+` and `*` |
| `typescript/regex-single-character-class` | Info | `[a]`, which is `a` |
| `typescript/useless-escape` | Info | `'\d'` and `/\-/`: the character is the same without it, or a `\\` was meant |
| `typescript/click-without-key` | Low | `onClick` on elements such as `div` without a role, `tabIndex` and key handler; and `onMouseOver` without `onFocus` |
| `typescript/table-without-headers` | Low | JSX tables with cells but no `<th>` (layout tables with `role="presentation"` are left out) |
| `typescript/button-without-type` | Low | `<button>` in a `<form>` without `type`: it submits the form |
| `typescript/missing-alt` | Medium | JSX `<img>`, `<area>`, `<input type="image">` and `<object>` without `alt`, `aria-label` or content |
| `typescript/missing-frame-title` | Low | JSX `<iframe>` without `title` |
| `typescript/media-without-captions` | Low | JSX `<video>` and `<audio>` without `<track kind="captions">` (muted ones are left out) |
| `typescript/missing-lang` | Low | JSX `<html>` without `lang` |
| `typescript/object-without-content` | Low | JSX `<object>` without text or elements for when it cannot be shown |
| `typescript/invalid-aria-value` | Low | `aria-*` attributes in JSX that WAI-ARIA does not define, or with a value it does not allow |
| `typescript/missing-aria-property` | Low | JSX elements with a role such as `checkbox` or `slider` without `aria-checked` or `aria-valuenow` |
| `typescript/unsupported-aria-property` | Low | Attributes such as `aria-checked` or `aria-selected` on JSX elements whose role does not have them, and ARIA on `meta`, `script`, `style`, `html` |
| `typescript/prefer-native-element` | Info (off by default) | `<div role="button">` in JSX, where `<button>` does the same and more |
| `typescript/invalid-aria-role` | Low | JSX `role` attributes with a role that WAI-ARIA does not define |
| `typescript/redundant-role` | Info | `<button role="button">` and `<nav role="navigation">` in JSX |
| `typescript/aria-activedescendant-not-focusable` | Low | Elements with `aria-activedescendant` that cannot have the focus: nothing announces the active child |
| `typescript/aria-hidden-focusable` | Medium | `aria-hidden` on JSX buttons, links with `href` and fields: the focus goes to something that is not announced |
| `typescript/missing-link-name` | Medium | JSX `<a>` without text, an image or a label |
| `typescript/invalid-autocomplete` | Low | JSX fields whose `autoComplete` is not one that browsers know |
| `typescript/positive-tabindex` | Low | JSX `tabIndex` of one or more, which takes the element out of the page's order |
| `typescript/interactive-role-on-structure` | Low | Interactive roles on headings, lists' owners, tables or landmarks, and roles such as `img` or `listitem` on buttons, links and fields |
| `typescript/link-as-button` | Low | JSX `<a>` with `onClick` and no address, or with `#` or `javascript:` as the address |
| `typescript/tabindex-on-static-element` | Low | `tabIndex={0}` on JSX elements without a role or handler |
| `typescript/access-key` | Info | JSX elements with `accessKey`, which takes keys that screen readers and browsers use |
| `typescript/empty-heading` | Low | JSX `<h1>` to `<h6>` without content |
| `typescript/redundant-alt` | Info | JSX `alt` texts with the word image, photo or picture |
| `typescript/role-without-focus` | Medium | JSX elements with a role such as `button` and a handler, which the keyboard cannot reach |
| `typescript/label-without-control` | Low | JSX `<label>` without `htmlFor` and without a field inside, or without text |
| `typescript/autofocus` | Info | JSX elements that take the focus when they appear |
| `typescript/scope-on-cell` | Info | JSX `scope` attributes on `<td>` and others |
| `typescript/constant-reassigned` | High | Assignments to a `const` or an imported name: they throw a `TypeError` |
| `typescript/loop-with-several-jumps` | Info (off by default) | Loops with more than one `break` or `continue` of their own |
| `typescript/magic-number` | Info (off by default) | Numbers other than -1, 0, 1, 2, 10 and 100 in the middle of the code, where a constant would say what they mean |
| `typescript/undefined-assigned` | Info (off by default) | `a = undefined`: `null` says that a value was left out on purpose |
| `typescript/flag-parameter` | Info (off by default) | Functions whose whole body is an `if`/`else` on a boolean parameter |
| `typescript/prefer-destructuring` | Info (off by default) | `const name = user.name`, where `const { name } = user` says it once |
| `typescript/repeated-union-type` | Info | A union of three or more types that a file writes three times or more |
| `typescript/optional-boolean-parameter` | Info (off by default) | `flag?: boolean` has three values; with `flag = false` it has two |
| `typescript/unused-prop` | Low | Members of the props type that a component's `{ … }` leaves out. Only types that this file uses once and does not export are checked |
| `typescript/jsx-lost-space` | Info (off by default) | Text on one line and an inline element on the next: JSX drops the line break, so the words stick together |
| `typescript/roundabout-date-copy` | Info | `new Date(date.getTime())`, where `new Date(date)` does the same |
| `typescript/mixed-spread-types` | Info | `[...(a ? [b] : '')]`: an empty string instead of an empty array only works by accident |
| `typescript/needlessly-nested-function` | Info (off by default) | Functions declared in another one that use none of its variables: they are made anew on each call |
| `typescript/error-without-message` | Low | `throw new Error()`: the log says nothing about what went wrong |
| `typescript/builtin-without-new` | Low | `Date()` gives a text, not a date; `Map()` and `Set()` throw; `Array(3)` works, but hides that it makes something |
| `typescript/blanket-eslint-disable` | Info | `// eslint-disable-next-line` that names no rule: it also hides the next mistake |
| `typescript/anonymous-default-export` | Info | `export default function () {}` and `export default () => {}`: stack traces and searches show no name |
| `typescript/for-each-call` | Info (off by default) | `array.forEach(…)`: `for…of` also takes `break`, `return` and `await` |
| `typescript/this-argument` | Info | `array.map(function (a) {…}, this)`: an arrow function already keeps `this` |
| `typescript/member-of-await` | Info (off by default) | `(await f()).data`: easy to misread. Destructure, or use a variable |
| `typescript/instanceof-builtin` | Low | `a instanceof Array` is false for arrays of another frame, and `'a' instanceof String` is always false |
| `typescript/roundabout-default-import` | Info | `import { default as a }` and `export { a as default }` |
| `typescript/negated-condition` | Info (off by default) | `if (!a) {…} else {…}`: turn it around, and the reader needs one step less |
| `typescript/object-as-default` | Info (off by default) | `function f(options = { a: 1, b: 2 })`: who passes `{ a: 3 }` loses `b` |
| `typescript/promise-of-one` | Info | `Promise.all([a])`: await the promise itself |
| `typescript/typeof-undefined` | Info (off by default) | `typeof a === 'undefined'`: `a === undefined` does the same for declared names |
| `typescript/empty-spread-fallback` | Info | `{ ...(a \|\| {}) }`: spreading `null` or `undefined` already adds nothing |
| `typescript/redundant-length-check` | Info | `a.length > 0 && a.some(…)`: `some` is already false for an empty array |
| `typescript/promise-in-async` | Info | `return Promise.resolve(a)` in an `async` function, which already wraps what it returns |
| `typescript/useless-spread` | Info | `[...[a, b]]`, `{ ...{ a } }`, `new Set([...a])` and `[...a.map(b)]` |
| `typescript/number-without-separators` | Info (off by default) | Numbers of seven digits or more without `_`: `1000000` or `10000000`? |
| `typescript/filter-first` | Info | `a.filter(…)[0]`, `.at(0)`, `.shift()` and `.pop()` look at every element: `find` and `findLast` stop at the first |
| `typescript/roundabout-flat` | Info | `[].concat(...a)` and `a.reduce((b, c) => b.concat(c), [])`, where `a.flat()` says it |
| `typescript/map-then-flat` | Info | `a.map(…).flat()`, where `flatMap` does both in one go |
| `typescript/find-index-of-value` | Info | `a.findIndex(b => b === c)`, where `a.indexOf(c)` says it |
| `typescript/search-for-existence` | Info | `a.filter(…).length > 0` and `a.find(…) !== undefined`, where `some` stops at the first and says it |
| `typescript/index-from-end` | Info | `a[a.length - 1]`, where `a.at(-1)` says it once |
| `typescript/file-reader` | Info | `reader.readAsText(blob)` and `readAsArrayBuffer`, where `await blob.text()` and `arrayBuffer()` need no events |
| `typescript/constant-set-in-constructor` | Info (off by default) | `this.count = 0` in a constructor, where the field itself can say `count = 0` |
| `typescript/char-code` | Info (off by default) | `charCodeAt` and `String.fromCharCode` see an emoji as two characters: `codePointAt` and `fromCodePoint` see one |
| `typescript/roundabout-now` | Info | `new Date().getTime()` and `+new Date()`, where `Date.now()` says it |
| `typescript/default-set-in-body` | Info | `a = a \|\| 'b'` as the first use of a parameter, where `function f(a = 'b')` says it |
| `typescript/data-attribute-access` | Info | `element.getAttribute('data-id')`, where `element.dataset.id` says it |
| `typescript/remove-child` | Info | `a.parentNode.removeChild(a)`, where `a.remove()` says it |
| `typescript/import-then-export` | Info | `import { a } from 'b'; export { a };`, where `export { a } from 'b'` says it |
| `typescript/window-global` | Info (off by default) | `window.a`, `self.a` and `global.a` each work in some places; `globalThis` works everywhere |
| `typescript/index-of-for-existence` | Info | `a.indexOf(b) !== -1`, where `a.includes(b)` says it |
| `typescript/ternary-as-min-max` | Info | `a > b ? a : b`, where `Math.max(a, b)` says it |
| `typescript/bitwise-truncation` | Info | `~~a` and `a \| 0`, which also cut numbers above 2³¹. `Math.trunc` says it and does not |
| `typescript/legacy-dom-insertion` | Info (off by default) | `insertBefore`, `replaceChild` and `insertAdjacentElement`, where `before`, `replaceWith` and `append` read better |
| `typescript/roundabout-math` | Info | `Math.sqrt(a * a + b * b)` (`Math.hypot`), `Math.log(a) / Math.LN10` (`Math.log10`) and `Math.log(a) * Math.LOG2E` (`Math.log2`) |
| `typescript/wrapped-conversion` | Info | `a.filter(b => Boolean(b))`, where `a.filter(Boolean)` says it |
| `typescript/length-minus-index` | Info | `a.slice(a.length - 2)`, where `a.slice(-2)` says it |
| `typescript/node-protocol` | Info (off by default) | `import 'fs'`, where `node:fs` cannot be confused with a package |
| `typescript/global-number-check` | Info | `isNaN('a')` is true: the global functions turn their argument into a number. `Number.isNaN` does not |
| `typescript/borrowed-method` | Info | `[].slice.call(a)` and `{}.hasOwnProperty.call(a, b)` make a value to read its method |
| `typescript/match-as-test` | Info | `if (a.match(/b/))`, where `/b/.test(a)` gives `true` or `false` and makes no array |
| `typescript/array-as-set` | Info (off by default) | A `const` array that the file only calls `includes` on: a `Set` finds it at once |
| `typescript/set-copied-for-size` | Info | `[...set].length` and `Array.from(new Set(a)).length`, where `size` says it |
| `typescript/repeated-push` | Info | `a.push(b); a.push(c);`, where `a.push(b, c)` does it at once. The same for `classList.add` and `remove` |
| `typescript/escaped-backslashes` | Info (off by default) | Strings with two or more `\\`, where `String.raw` writes them once |
| `typescript/global-replace` | Info | `a.replace(/b/g, 'c')`, where `a.replaceAll('b', 'c')` says it |
| `typescript/trim-left-right` | Info | Old names of `trimStart` and `trimEnd`: in Arabic and Hebrew the start is on the right |
| `typescript/clone-through-json` | Low | `JSON.parse(JSON.stringify(a))` turns dates into text and drops `undefined`, `Map` and `Set`. `structuredClone` keeps them |
| `typescript/generic-error-for-type` | Info | `if (typeof a !== 'string') throw new Error(…)` |
| `typescript/empty-import` | Info | `import {} from 'a'`: write `import 'a'` if it is there for its effects, or remove it |
| `typescript/lodash-for-native` | Info (off by default) | `_.map`, `_.isArray`, `_.keys` and others that arrays and objects have themselves |
| `typescript/shallow-clone-mutated` | Medium | `const b = _.clone(a); b.c.d = 1`: the copy shares its nested objects, so `a` changes too. The same for `{ ...a }` |
| `typescript/jquery-for-native` | Info | `$.trim`, `$.isArray`, `$.parseJSON`, `$.now` and others, which jQuery itself deprecated |
| `typescript/axios-for-native` | Info | `axios.all` and `axios.spread`, which Axios itself deprecated for `Promise.all` |
| `typescript/test-timeout-disabled` | Low | `this.timeout(0)` in Mocha, and numbers too large for a timer, which turn the limit off too |
| `typescript/ambiguous-link` | Info (off by default) | Two links of a file with the same text and different targets (WCAG 2.4.4) |
| `typescript/hardcoded-wallet-phrase` | High | Texts of 12, 15, 18, 21 or 24 words given to `fromMnemonic`, `fromPhrase` or `mnemonicToSeed`, or kept in a variable named after a mnemonic |

`StringFlow` decides whether a string is built at run time (templates, `+`, `concat`/`join`, through local
variables), `RequestData` whether a value comes from an HTTP request, `Urls` whether a URL's start fixes where it points, and `Calls` names calls and functions; sinks are found through `TsSyntaxTree.Resolve`, so only `child_process`'s `exec` counts as a command.
