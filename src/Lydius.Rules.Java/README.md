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
| `java/weak-hash` | Medium | MD2, MD4, MD5 and SHA-1 in `MessageDigest.getInstance`, Commons Codec `DigestUtils` and Guava `Hashing` |
| `java/weak-cipher` | High (Medium for Triple DES, ECB and plain `"AES"`) | DES, RC2, RC4, Blowfish, Triple DES and ECB in `Cipher.getInstance` |
| `java/insecure-random` | Medium | `Math.random()`, `new Random()`, `ThreadLocalRandom` and `RandomStringUtils` making tokens, passwords, keys, salts or codes |
| `java/unsafe-deserialization` | High | `ObjectInputStream.readObject` without an `ObjectInputFilter`, `XMLDecoder`, XStream without allowed types, Jackson default typing, SnakeYAML `new Yaml().load` |
| `java/xxe` | High | XML parsers (`DocumentBuilderFactory`, `SAXParserFactory`, `XMLInputFactory`, `TransformerFactory`, `SchemaFactory`, `XMLReaderFactory`, dom4j, JDOM) used without turning off DTDs or external entities |
| `java/tls-validation-disabled` | High | Trust managers that accept any certificate, host name verifiers that accept any host, `NoopHostnameVerifier`, `TrustAllStrategy`, `InsecureTrustManagerFactory` |
| `java/hardcoded-credential` | High (Low for local connection strings) | String literals in password/secret/token variables, fields and setters, `DriverManager.getConnection` passwords and connection strings |
| `java/empty-catch` | Low | `catch` blocks with nothing in them, not even a comment, unless the exception is named `ignored`, `ignore`, `expected` or `_` |
| `java/finalize-called` | Medium | `finalize()` called by code: the object is cleaned up while still in use, and again by the garbage collector |
| `java/jump-in-finally` | Medium | `return`, `throw`, `break` or `continue` in `finally`: it drops the exception, or the value, on its way out |
| `java/wrong-finalize-signature` | Medium | `finalize` methods with parameters or a result, and public ones that anyone can call |
| `java/equals-parameter-type` | Medium | `equals(Type other)` overloads `equals` instead of overriding it: collections call the other one |
| `java/equals-without-hashcode` | Medium | Classes that override only one of the two: equal objects land in different places of a `HashMap` |
| `java/thread-run-called` | High | `thread.run()` runs the work in the current thread; `start()` runs it in the new one |
| `java/misspelled-object-method` | Medium | Methods named `tostring`, `hashcode` or `equal`, which override nothing |
| `java/parameter-overwritten` | Low | Methods whose first statement gives a parameter a new value without reading it |
| `java/float-equality` | Low | `==` and `!=` between a `double` or `float` and a fraction or another calculation: `0.1 + 0.2 == 0.3` is false |
| `java/stringbuilder-from-char` | High | `new StringBuilder('a')` sets the capacity to 97 instead of adding the letter |
| `java/self-assignment` | Medium | Assignments of a variable or field to itself |
| `java/single-iteration-loop` | Medium | Loops whose body always ends with `return`, `throw` or `break` |
| `java/identical-operands` | Medium | `a == a`, `a && a`, `a - a` and `a.equals(a)`: one of the two was meant to be something else |
| `java/next-in-has-next` | Medium | `hasNext()` methods that call `next()`: asking twice skips an element |
| `java/lock-on-value` | High | `synchronized` on a `String`, `Integer`, `LocalDate`, `Optional`…: other code may hold the same object |
| `java/repeated-condition` | Medium | `else if` with a condition that an earlier branch has |
| `java/class-compared-by-name` | Medium | `getClass().getName().equals("…")`: another class can have the name, and renaming breaks it |
| `java/externalizable-without-constructor` | Medium | `Externalizable` classes need a public constructor without parameters to be read |
| `java/wrong-serialization-signature` | Medium | `writeObject`, `readObject`, `readObjectNoData`, `writeReplace` and `readResolve` with another signature than the one Java looks for |
| `java/unchecked-equals-cast` | Medium | `equals(Object)` methods that cast their argument without testing its type: they throw for other objects and for `null` |
| `java/invalid-date-value` | Medium | `LocalDate.of(2024, 13, 1)`, `LocalTime.of(25, 0)`, `calendar.set(2024, 12, 1)` (months of `Calendar` start at 0) |
| `java/bigdecimal-from-double` | Medium | `new BigDecimal(0.1)` is 0.1000000000000000055… |
| `java/collection-passed-to-itself` | Medium | `list.addAll(list)`, `list.removeAll(list)` and `list.add(list)` |
| `java/array-tostring` | Medium | `array.toString()` gives something like `[I@1b6d3586`, and `equals` compares the references |
| `java/random-not-reused` | Low | `new Random().nextInt()`, and `Random` objects created in a method that uses them once |
| `java/pointless-string-operation` | Low | `text.contains(text)`, `text.replace("a", "a")`, `text.substring(0)` |
| `java/scheduled-pool-without-threads` | High | `new ScheduledThreadPoolExecutor(0)` and `newScheduledThreadPool(0)` may never run anything, or keep a processor busy |
| `java/useless-increment` | Medium | `i = i++` and `return i++` for a local variable: the new value is never used |
| `java/thread-without-run` | Medium | Classes that extend `Thread` without a `run` method, and `new Thread()` without one: `start()` does nothing |
| `java/interrupt-swallowed` | Medium | `catch (InterruptedException e)` that neither throws nor calls `Thread.currentThread().interrupt()`: nobody learns that the thread should stop |
| `java/finalizers-on-exit` | High | `System.runFinalizersOnExit` and `Runtime.runFinalizersOnExit`: objects are finalized while other threads use them |
| `java/unnecessary-boxing` | Info | `Integer.valueOf(x).intValue()`, `new Integer(3).intValue()` and `Integer.valueOf(…)` given to an `int` |
| `java/mixed-boxes-in-ternary` | Medium | `flag ? integer : dbl` turns both into `double`, and throws for `null` |
| `java/unrelated-equals` | Medium | `text.equals(number)`, an array with something else, or anything with `null` |
| `java/asymmetric-equals` | Medium | `equals` that compares `getClass()` with a fixed class: an object of a subclass is not equal to itself |
| `java/float-math` | Low | Sums and products of `float` values that go into a `double`: the digits are already lost |
| `java/compare-to-min-value` | Medium | `return Integer.MIN_VALUE` in `compareTo` or `compare`: with its sign changed it is still negative |
| `java/double-checked-locking` | High | A field tested before and inside `synchronized` that is not `volatile`: another thread can see a half-made object |
| `java/wrong-collection-argument` | Medium | `contains`, `remove`, `indexOf`, `get` and `containsKey` with a value of another type than the elements: they never find it |
| `java/useless-shift` | Medium | `x << 32` for an `int` and `x >> 64` for a `long`, which do nothing |
| `java/cast-after-operation` | Medium | `long a = x * 1000` with `int` numbers may overflow first, and `double b = x / 2` drops the fraction |
| `java/compare-result-checked-for-one` | Medium | `a.compareTo(b) == 1`: only the sign means something |
| `java/ignored-result` | Medium | Calls of methods that only give a result as a statement: `text.trim();`, `list.stream().map(…);`, `file.delete();`, `lock.tryLock();` |
| `java/atomic-equals` | Medium | `AtomicInteger.equals` compares the objects, not the numbers in them |
| `java/null-from-tostring` | Medium | `return null` in `toString()` or `clone()` |
| `java/mutable-servlet-field` | High | Fields of an `HttpServlet` or `@Stateless` bean that methods assign: all requests share them |
| `java/proxied-method-not-public` | Medium | `@Transactional`, `@Async` or `@Cacheable` on private or final methods: Spring cannot step in |
| `java/thread-as-monitor` | Medium | `thread.wait()` and `thread.notify()`: the JVM uses the same monitor for the thread's state |
| `java/loop-in-wrong-direction` | High | `for (int i = 0; i < 10; i--)`: the loop runs until the number overflows |
| `java/loop-never-runs` | Medium | `for` loops whose condition is false for the first value |
| `java/next-without-exception` | Medium | `Iterator.next()` methods that neither throw it nor call another `next` or `get` |
| `java/wait-without-lock` | High | `this.wait()`, `notify()` in a method that is not `synchronized` and has no `synchronized` block: they throw |
| `java/invalid-format-string` | High | `String.format` and `printf` with fewer arguments than the text asks for, or with an unknown conversion: they throw |
| `java/sleep-with-lock` | Medium | `Thread.sleep` in `synchronized` code: every other thread waits as well |
| `java/lock-on-changing-field` | High | `synchronized` on a field that is not `final`: after an assignment, two threads hold different locks |
| `java/notify-instead-of-notify-all` | Low | `notify()` wakes one thread of those waiting, maybe not the one that can go on |
| `java/ignored-read` | Medium | `stream.read(buffer);`, `skip(n);` and `readLine();` as statements: they may read less than asked |
| `java/abs-of-hash` | Medium | `Math.abs(x.hashCode())` and `Math.abs(random.nextInt())`: the absolute value of `MIN_VALUE` is negative |
| `java/sql-index-zero` | High | `resultSet.getString(0)` and `statement.setString(0, …)`: they count from 1. Also parameters beyond the number of `?` |
| `java/reversed-operator` | High | `a =+ 1` and `a =- 1`, which assign plus or minus one |
| `java/repeated-prefix-operator` | Medium | `!!flag`, `- -a` and `~~bits`, which cancel out |
| `java/optional-null` | High | Methods that return `Optional` with `return null`, and comparisons of an `Optional` with `null` |
| `java/shared-formatter` | High | `static` fields of types that are not safe for several threads: `SimpleDateFormat`, `Calendar`, `Matcher`, `DocumentBuilder`… |
| `java/half-synchronized-property` | Medium | A `synchronized` setter whose getter is not (and is not `volatile`): readers may see an old value |
| `java/untyped-to-array` | Medium | `(String[]) list.toArray()` throws: the array is an `Object[]` |
| `java/signed-byte-in-shift` | Medium | `(b[0] << 8) + b[1]`: a negative byte fills the upper bits with ones |
| `java/volatile-reference` | Low (off by default) | `volatile` on an array: the reference is safe, its elements are not |
| `java/volatile-increment` | High | `count++` and `flag = !flag` on `volatile` fields: two threads can read the same value first |
| `java/assert-with-side-effect` | Medium | `assert list.remove(x)` and `assert i++ < 3`: without `-ea` the change does not happen |
| `java/double-brace-initialization` | Low | `new HashMap<>() {{ put(…); }}` makes a class that keeps the outer object alive |
| `java/same-branches` | Medium | `if`/`else` chains, `switch` statements and conditional expressions whose branches are all equal |
| `java/pointless-size-check` | Medium | `list.size() >= 0` is always true and `array.length < 0` never |
| `java/exception-not-thrown` | High | `new IllegalStateException("…");` as a statement |
| `java/week-year-format` | High | `YYYY` is the year of the week, which differs from `yyyy` around New Year (formats with `ww` are left out) |
| `java/map-value-replaced` | Medium | Two `put` calls or assignments in a row with the same key |
| `java/accessor-of-another-field` | Medium | `getName()` that returns a field other than the existing `name`, and `setName` that never writes it |
| `java/iterator-returns-this` | Medium | `Iterable.iterator()` with `return this;`: the object can be walked only once |
| `java/compare-to-overloaded` | Medium | `compareTo(X)` in a class that implements `Comparable<Y>` |
| `java/read-returns-signed-byte` | Medium | `InputStream.read()` methods that return a `byte` as it is: 0xFF looks like the end |
| `java/reference-equality` | High | `==` and `!=` between two `String` or two boxed values: it compares references |
| `java/thread-local-not-removed` | Low (off by default) | `ThreadLocal` fields on which nothing calls `remove()`: thread pools keep the value |
| `java/computeifabsent-null` | Medium | `map.computeIfAbsent(key, k -> null)`: nothing is stored |
| `java/record-with-array` | Medium | Records with array components that do not override `equals`: two with the same elements are not equal |
| `java/record-serialization-ignored` | Low | `writeObject`, `readObject`, `serialPersistentFields` and a `serialVersionUID` of 0 in records |
| `java/virtual-thread-settings` | Low | `setPriority` and `setDaemon(false)` on `Thread.ofVirtual()` and `startVirtualThread` threads |
| `java/clamp-range` | High | `Math.clamp(value, max, min)` with a minimum above the maximum: it throws |
| `java/incompatible-mask` | Medium | `(x & 1) == 2`: the mask has already removed the bits |
| `java/zero-mask` | Medium | `x & 0`, `x \| 0`, `x ^ 0` and `x & -1` |
| `java/unsupported-time-unit` | High | `instant.plus(1, ChronoUnit.MONTHS)` and `truncatedTo(ChronoUnit.YEARS)`: they throw |
| `java/nan-comparison` | High | `x == Double.NaN` is always false |
| `java/bigdecimal-equals` | Medium | `new BigDecimal("1.0").equals(new BigDecimal("1.00"))` is false: the number of decimals counts |
| `java/dot-as-regex` | High | `text.split(".")` and `replaceAll(".", "")`: a dot matches every character |
| `java/subtraction-in-comparator` | Medium | `return a.x - b.x` in `compareTo` or `compare`: large numbers overflow and change the sign |
| `java/duplicate-in-immutable-collection` | High | `Set.of("a", "a")` and `Map.of("a", 1, "a", 2)` throw |
| `java/time-zone-by-text` | Low | Constant ids that are no zone (`"CET+1"`, `"Madrid"`): Java then uses GMT without a word |
| `java/content-equals` | Medium | `text.equals(builder)` is always false |
| `java/identity-map-with-boxes` | Medium | `IdentityHashMap<Integer, …>` compares references, which differ for equal numbers |
| `java/message-digest-field` | High | `MessageDigest`, `Mac` and `Cipher` objects in static fields: two threads mix up their data |
| `java/get-instance-makes-new` | Low | Static `getInstance()` without parameters whose body is `return new …` |
| `java/read-cast-before-check` | Medium | `(byte) stream.read()`: the end, -1, becomes a normal value |
| `java/seconds-as-timestamp` | Medium | `(int) System.currentTimeMillis()`, and `x * 1000` of an `int` given to `new Date(…)`: both overflow |
| `java/scheduled-with-parameters` | High | Spring refuses to start: scheduled methods take no arguments |
| `java/event-listener-parameters` | High | Event listeners take one event at most |
| `java/async-result` | Medium | Callers of an `@Async` method always get `null`, unless it returns `void` or a `Future` |
| `java/async-in-configuration` | Medium | Spring does not support `@Async` methods in configuration classes |
| `java/several-autowired-constructors` | High | Spring can only use one constructor that is required |
| `java/qualifier-on-bean` | Low | The name of the bean comes from `@Bean`; the qualifier only adds another |
| `java/path-variable-mismatch` | High | `@PathVariable String id` where neither the method's nor the class's route has `{id}` |
| `java/invalid-spel` | High | `@Value("${a")` and `@Value("#{b")` without the closing brace |
| `java/value-without-expression` | Medium | `@Value("app.name")` injects the text itself; `${app.name}` the property |
| `java/final-configuration` | High | Spring makes a subclass of configuration classes and refuses final ones |
| `java/final-entity` | Medium | `final` on `@Entity` classes and their methods: lazy loading needs a subclass |
| `java/merge-result-ignored` | Medium | `entityManager.merge(entity);`: later changes to `entity` are not saved; those to the result are |
| `java/constraint-on-static` | Medium | `@NotNull`, `@Size`… on `static` fields: Bean Validation never looks at them |
| `java/mixed-persistence-annotations` | Medium | Entities with `@Id` or `@Column` on fields and on getters: the provider only reads those of the place where `@Id` is |
| `java/default-package-scan` | Medium | `@SpringBootApplication` or `@ComponentScan` in a class without a package: Spring reads every library |
| `java/scoped-controller` | Medium | `@Controller` classes with `@Scope` other than singleton: a sign that they keep state |
| `java/lost-session-attributes` | Low | `@SessionAttributes` controllers that never call `setComplete()`: the attributes stay in the session |
| `java/not-serializable-in-session` | Medium | `session.setAttribute` with a new object of a class of the same file that is not `Serializable` |
| `java/reflection-of-source-annotation` | Medium | `getAnnotation(Override.class)`, `SuppressWarnings` and annotations of the file without `RUNTIME` retention: always `null` |
| `java/changing-set-in-hash` | Medium | `HashSet` or `HashMap` keys of a class of the same file that has `equals` but no `hashCode` |
| `java/synchronized-dropped-in-override` | Medium | Overrides in the same file of a `synchronized` method that are not synchronized |
| `java/subclass-used-while-loading` | Medium | `static` fields set to a new object of a class of the same file that extends this one: two threads loading them wait for each other |
| `java/insecure-cookie` | Medium | `setSecure(false)`, `setHttpOnly(false)`, `secure(false)`, and new cookies of the servlet API that the method never sets as `Secure` and `HttpOnly` |
| `java/predictable-seed` | High | `new SecureRandom("…".getBytes())` and `setSeed` with a constant or the clock: the numbers can be computed |
| `java/predictable-iv` | High | `IvParameterSpec` and `GCMParameterSpec` with constant bytes or an array nobody fills |
| `java/weak-password-hashing` | High | `PBEKeySpec` with constant salt or under 100,000 iterations, and Spring's `NoOpPasswordEncoder`, `StandardPasswordEncoder`, `MessageDigestPasswordEncoder`, `Md4PasswordEncoder` and `LdapShaPasswordEncoder` |
| `java/weak-crypto-key` | High | RSA, DSA and DH keys under 2048 bits, AES keys under 128 and curves under 224 bits |
| `java/weak-tls-protocol` | High | `SSLContext.getInstance("SSL")`, `"SSLv3"`, `"TLSv1"` and `"TLSv1.1"`, `setEnabledProtocols` with them, and OkHttp's `TLS_1_0` |
| `java/unauthenticated-ldap` | High | `Context.SECURITY_AUTHENTICATION` set to `"none"` |
| `java/ldap-object-deserialization` | High | `SearchControls` with `returningObjFlag` true: the directory decides which classes are loaded |
| `java/csrf-disabled` | Medium | Spring Security's `csrf().disable()`, `csrf(c -> c.disable())`, `csrf(AbstractHttpConfigurer::disable)` and `ignoringAntMatchers` |
| `java/debug-in-production` | Medium | `e.printStackTrace()` and `@EnableWebSecurity(debug = true)` |
| `java/unsafe-jackson-typing` | High | `enableDefaultTyping()` and `@JsonTypeInfo(use = Id.CLASS)`: the sender picks the class to create |
| `java/bean-population` | High | `BeanUtils.populate(bean, request.getParameterMap())`: the caller can set any property, also of the class loader |
| `java/unreachable-security-rule` | High | Spring Security matchers after one that covers them: `/**` or `/admin/**` before `/admin/login`. Only the first match counts |
| `java/entity-as-request-body` | Medium | `@RequestBody`, `@ModelAttribute` or plain parameters of a class of the same file that is an `@Entity`: callers can set every column |
| `java/permissive-cors` | Medium | `Access-Control-Allow-Origin: *`, `@CrossOrigin` without origins or with `*`, `allowedOrigins("*")` and `addAllowedOrigin("*")` |
| `java/template-escaping-disabled` | Medium | JMustache's `escapeHTML(false)` and Freemarker's `setAutoEscapingPolicy(DISABLE_AUTO_ESCAPING_POLICY)` |
| `java/unsafe-activemq` | High | `ActiveMQConnectionFactory.setTrustAllPackages(true)`: messages can create any object |
| `java/cleartext-protocol` | Medium | Constant `http://`, `ftp://` and `telnet://` addresses of other machines, and `FTPClient`, `TelnetClient` and `SMTPClient` of Apache Commons Net |
| `java/public-writable-directory` | Low | Constant paths under `/tmp` and `/var/tmp`, and `System.getenv("TMPDIR")` |
| `java/insecure-temp-file` | High | `File.createTempFile(…)`, `delete()` and `mkdir()` on the same variable: someone else can create it in between |
| `java/world-accessible-file` | Medium | `PosixFilePermission.OTHERS_*`, `"rwxrwxrwx"`, `setWritable(true, false)` and `chmod 777` |
| `java/jwt-validation-disabled` | High | `Algorithm.none()` of java-jwt, and jjwt's `parse(…)` on a parser with a key, which accepts unsigned tokens |
| `java/saml-comments` | High | `setIgnoreComments(false)` on OpenSAML parser pools: `admin<!---->@evil` can be read as `admin` |
| `java/version-disclosure` | Low | `Server` and `X-Powered-By` headers with a constant value |
| `java/request-size-limit-disabled` | Medium | `setMaxUploadSize(-1)`, `setMaxFileSize(DataSize.ofBytes(-1))` and `@MultipartConfig` without `maxFileSize` |
| `java/user-enumeration` | Medium | `setHideUserNotFoundExceptions(false)` of Spring Security |
| `java/access-decision-always-granted` | High | Spring Security voters and `hasPermission` methods whose body only returns `ACCESS_GRANTED` or `true` |
| `java/session-fixation` | High | Spring Security's `sessionFixation().none()`: a session id that an attacker planted stays valid |
| `java/xmlrpc-extensions` | High | `setEnabledForExtensions(true)` of Apache XML-RPC: requests can carry serialized Java objects |
| `java/empty-database-password` | High | `DriverManager.getConnection(url, user, "")` |
| `java/session-id-from-request` | High | `request.getRequestedSessionId()`: it is what the caller sent, valid or not |
| `java/custom-crypto` | Medium | Classes that extend `MessageDigest` or `CipherSpi` |
| `java/route-without-method` | Low | `@RequestMapping` on a method without `method`, or with a method that only reads next to one that writes |
| `java/command-from-path` | Low (off by default) | `Runtime.exec` and `ProcessBuilder` with a constant command without its directory |
| `java/regex-dos` | Medium | Constant regexes with a nested quantifier, such as `(a+)+` or `^(\w+\s?)*$`: a crafted text keeps them busy for years |
| `java/hardcoded-ip` | Low | IP addresses in the code, those of the machine itself, documentation ranges and netmasks aside |
| `java/log-injection` | Medium (off by default) | Logger calls with `request.getParameter(…)` or `getHeader(…)` as an argument: line breaks in it make false entries |
| `java/case-insensitive-unicode-regex` | Low | `Pattern.CASE_INSENSITIVE` with letters outside ASCII: without `UNICODE_CASE`, `É` does not match `é` |
| `java/possessive-quantifier-fails` | High | `.*+x` and `\d++\d`: the first part takes all, so the rest never matches |
| `java/regex-boundary-never-matches` | High | `$a` and `a^`: nothing comes after the end or before the start (without `MULTILINE`) |
| `java/regex-group-missing` | High | `(a)\2` in a pattern: the second group is not there |
| `java/regex-named-group-missing` | High | `matcher.group("name")` when the only pattern of the file has other names |
| `java/replacement-group-missing` | Medium | `text.replaceAll("(a)", "$2")`: it throws |
| `java/regex-in-loop` | Low | `Pattern.compile` with a constant in a method, or `matches`/`replaceAll` with one in a loop |
| `java/replace-all-without-regex` | Info | `text.replaceAll("abc", "d")`: `replace` does the same without a regex |
| `java/lazy-dot-before-delimiter` | Info (off by default) | `<.+?>`, which `<[^>]+>` does without going back |
| `java/test-without-assertion` | Low (off by default) | Test methods that call nothing named like an assertion, verification or expectation |
| `java/ignored-test` | Low | `@Ignore` and `@Disabled` without a text |
| `java/test-class-without-tests` | Medium | Classes named `…Test` or `…Tests` that extend nothing and have no test method |
| `java/sleep-in-test` | Low | `Thread.sleep` in a test: too short on a busy machine, too long on others |
| `java/constant-assertion` | Low | `assertTrue(true)`, `assertEquals(true, x)`, `assertEquals(null, x)` |
| `java/incomplete-assertion` | Medium | `assertThat(x);`, `verify(mock);` and `when(x);` as statements |
| `java/swapped-assertion-arguments` | Low | `assertEquals(actual, "expected")`: the message says it the wrong way round |
| `java/assertion-of-itself` | Medium | `assertEquals(a, a)` and `assertThat(a).isEqualTo(a)` |
| `java/several-calls-in-assert-throws` | Low | Lambdas of `assertThrows` with more than one statement: any of them may throw |
| `java/assert-throws-by-hand` | Low | `try { …; fail(); } catch`, `@Test(expected = …)` and `ExpectedException`: `assertThrows` also says which call threw |
| `java/assertion-swallowed-by-catch` | Medium | `assert…` in a `try` whose `catch` takes `AssertionError`, `Error` or `Throwable`: it never fails |
| `java/nested-test-class` | Medium | Inner (not static) classes with JUnit 5 tests but without `@Nested`: they do not run |
| `java/test-not-run` | High | `private`, `static` or non-void `@Test` methods, which JUnit 5 skips without a failure |
| `java/assertj-description-too-late` | Medium | `assertThat(a).isTrue().as("…")` and `.usingComparator(…)` at the end: they apply to what follows, which is nothing |
| `java/assertion-in-production` | Medium | JUnit and AssertJ assertions in files with Spring or CDI components |
| `java/competing-test-annotations` | High | `@Test` together with `@ParameterizedTest`, `@RepeatedTest` or `@TestFactory`: the test runs twice, or fails |
| `java/mocks-not-initialized` | Medium | `@Mock` fields in a class without `@ExtendWith`, `@RunWith`, a rule or `openMocks`: they are `null` |
| `java/mixed-argument-matchers` | High | `verify(a).b(any(), 1)`: Mockito wants matchers for all arguments, and throws |
| `java/superfluous-eq-matcher` | Info | `verify(a).b(eq(1), eq(2))`, which `b(1, 2)` says |
| `java/lifecycle-method-twice` | Low | Several `@BeforeEach`, `@AfterEach`, `@BeforeAll` or `@AfterAll` methods in a class: their order is not fixed |
| `java/assert-in-test` | Low | The `assert` keyword in tests: it does nothing without `-ea` |
| `java/mixed-junit-versions` | Low | `org.junit.Assert`, `@Before` and `@After` of JUnit 4 in a file with `org.junit.jupiter` tests |
| `java/random-test-data` | Low (off by default) | `new Random()`, `UUID.randomUUID()` and `Math.random()` in tests: a failure cannot be repeated |
| `java/current-time-in-test` | Low (off by default) | `LocalDate.now()` and the like in tests: they fail on some days |
| `java/too-many-assertions` | Low (off by default) | Test methods with more assertions than the maximum |
| `java/public-junit5-test` | Info (off by default) | `public` on JUnit 5 test classes and methods, which they do not need |
| `java/roundabout-assertion` | Low | `assertTrue(a.equals(b))`, `assertTrue(a == null)` and `assertThat(a.size()).isEqualTo(3)`: the failure does not show the values |
| `java/test-without-annotation` | Medium | Classes with JUnit 4 or 5 tests and `public void test…()` methods without `@Test`: they are not run |
| `java/invalid-regex` | High | Constant patterns of `Pattern.compile`, `matches`, `replaceAll` and `split` with a syntax error: the call throws |
| `java/regex-matches-nothing-repeated` | Medium | `(a*)*` and `(a\|b?)+`: the repeated part can match the empty text |
| `java/complex-regex` | Low (off by default) | Regexes with a higher complexity (alternatives, quantifiers, classes and lookarounds, more when nested) than the maximum |
| `java/mixed-regex-anchors` | Medium | `^a\|b\|c$` matches texts that start with `a`, contain `b` or end with `c`; `^(?:a\|b\|c)$` was probably meant |
| `java/combined-character-in-class` | Medium | Emoji with a skin tone, flags and letters with a combining accent in `[…]`: the class matches each part on its own |
| `java/duplicate-in-regex-class` | Low | Classes that name a character twice, or one that a range or `\w`, `\d`, `\s` of the class already covers |
| `java/useless-lazy-quantifier` | Low | `/a+?/` at the end of a regex: it always stops as early as it can |
| `java/regex-single-character-alternatives` | Info | `a\|b\|c`, which `[abc]` does faster |
| `java/empty-regex-alternative` | Medium | `(a\|\|b)` and `(a\|)`: one `\|` too many matches anything |
| `java/repeated-spaces-in-regex` | Info | Two or more spaces in a row: readers cannot count them |
| `java/empty-regex-group` | Low | `()` matches nothing: a parenthesis was not escaped |
| `java/verbose-regex` | Info | `[0-9]`, `[A-Za-z0-9_]`, `{0,1}`, `{1,}` and `{0,}`, which are `\d`, `\w`, `?`, `+` and `*` |
| `java/regex-single-character-class` | Info | `[a]`, which is `a` |
| `java/method-naming` | Low (off by default) | Methods whose name is not camelCase (test methods are left out) |
| `java/type-naming` | Low (off by default) | Classes, interfaces, enums and records whose name is not PascalCase, and type parameters that are not one capital letter or PascalCase |
| `java/constant-naming` | Low (off by default) | `static final` fields with a constant value whose name is not UPPER_CASE |
| `java/variable-naming` | Low (off by default) | Fields (constants aside), local variables and parameters whose name is not camelCase |
| `java/package-naming` | Low (off by default) | Packages with capital letters |
| `java/member-names-alike` | Low | Two methods, or a method and a field of another kind, whose names differ only in capital letters |
| `java/method-named-like-class` | Medium | Methods named like their class, which look like a constructor with a return type by mistake |
| `java/restricted-name` | Low | Variables, fields and types named `var`, `record`, `yield`, `sealed`, `permits` or `_` |
| `java/misleading-exception-name` | Low | Classes named `…Exception` that extend nothing |
| `java/name-of-parent` | Low | `class Date extends java.util.Date` |
| `java/boolean-method-naming` | Info (off by default) | `boolean getX()` methods |
| `java/file-too-long` | Low (off by default) | Files with more lines than the maximum |
| `java/method-too-long` | Low (off by default) | Methods with more lines than the maximum |
| `java/lambda-too-long` | Low (off by default) | Lambdas and anonymous classes with more lines than the maximum |
| `java/too-many-parameters` | Low (off by default) | Methods and constructors with more parameters than the maximum (overrides are left out) |
| `java/too-many-members` | Low (off by default) | Classes with more methods, or more fields, than the maximum |
| `java/complex-condition` | Low (off by default) | Expressions with more `&&`, `\|\|` and `?:` than the maximum |
| `java/deep-nesting` | Low (off by default) | `if`, loops, `switch` and `try` nested deeper than the maximum |
| `java/cognitive-complexity` | Low (off by default) | Methods with a higher cognitive complexity than the maximum: branches and loops count, more when nested |
| `java/cyclomatic-complexity` | Low (off by default) | Methods with more paths than the maximum: 1, plus 1 for each branch, loop, `case`, `&&` and `\|\|` |
| `java/too-many-returns` | Low (off by default) | Methods with more `return` statements than the maximum |
| `java/too-many-switch-cases` | Low (off by default) | `switch` with more cases than the maximum |
| `java/long-switch-case` | Low (off by default) | Cases with more lines than the maximum |
| `java/duplicate-string-literal` | Low (off by default) | String literals of 5 characters or more written more often than the maximum in one file, annotations left out |
| `java/deep-inheritance` | Low (off by default) | Classes with more parents, counted within the file, than the maximum |
| `java/console-output` | Low (off by default) | `System.out` and `System.err` |
| `java/unused-label` | Low | Labels that no `break` or `continue` names |
| `java/label` | Info (off by default) | Labeled statements |
| `java/collapsible-if` | Low | An `if` without `else` whose only statement is another one |
| `java/unused-private-member` | Low | Private fields, methods, constructors aside, and classes that nothing in the file names (those with annotations are left out) |
| `java/unused-local` | Low | Local variables that nothing reads after they are declared |
| `java/unused-parameter` | Low | Parameters of private methods that the body never names |
| `java/unused-type-parameter` | Low | Type parameters that the method or class never names |
| `java/unused-import` | Info | Imports of a type or static member that the file never names, also not in its comments, and imports of `java.lang` |
| `java/unused-throws` | Low | `throws` with the same exception twice, a runtime exception, or one that another in the list covers |
| `java/redundant-parentheses` | Info | `((a))` |
| `java/finalize-overridden` | Medium | `finalize()` methods: they run late or never, and Java will remove them |
| `java/empty-statement` | Low | A `;` on its own after another statement or a block |
| `java/shadowed-field` | Low | Local variables with the name of a field of the class (parameters are left out) |
| `java/utility-class-constructor` | Low | Classes with only static members and no constructor |
| `java/general-exception-thrown` | Low | `throw new Exception(…)`, `RuntimeException`, `Error` or `Throwable` |
| `java/assignment-in-expression` | Low | Assignments in conditions, arguments and other expressions (loop conditions such as `while ((x = read()) != -1)` are left out) |
| `java/deprecated-without-explanation` | Info (off by default) | `@Deprecated` elements without a `@deprecated` tag in their Javadoc |
| `java/modifier-order` | Info (off by default) | `static public`, `final static` |
| `java/redundant-boolean-literal` | Info | `a == true`, `a != false`, `!true` and `a ? true : false` |
| `java/if-returning-booleans` | Low | `if (a) { return true; } else { return false; }` |
| `java/literal-on-the-right` | Info (off by default) | `a.equals("b")` throws when `a` is `null`; `"b".equals(a)` does not |
| `java/todo-comment` | Info (off by default) | Comments with `TODO` or `FIXME` |
| `java/nested-try` | Info (off by default) | `try` statements with a `catch` directly in the body of another |
| `java/exit-call` | Low | `System.exit`, `Runtime.exit` and `halt` outside `main` |
| `java/old-collection` | Low | Old synchronized classes: `ArrayList`, `HashMap`, `ArrayDeque` and `StringBuilder` are faster |
| `java/count-instead-of-empty` | Info | `list.size() == 0` and `text.length() == 0`, which `isEmpty()` says |
| `java/case-changed-for-comparison` | Low | `a.toLowerCase().equals(b.toLowerCase())` |
| `java/boxed-only-for-tostring` | Info | `new Integer(3).toString()` and `"" + number` |
| `java/missing-override` | Info | `toString()`, `equals(Object)`, `hashCode()` and methods of a parent in the same file without `@Override` |
| `java/mutable-exception-field` | Low | Fields of exception classes that are not `final` |
| `java/swallowed-exception` | Low (off by default) | `throw new X("…")` in a `catch` that does not pass the caught exception on |
| `java/null-collection-returned` | Low | Methods that return a collection or an array with `return null` |
| `java/instance-initializer` | Low | Blocks directly in a class: their code belongs in a constructor |
| `java/error-caught` | Medium | `catch` of `Throwable`, `Error`, `NullPointerException` or `IllegalMonitorStateException` |
| `java/clone-without-cloneable` | Medium | `clone()` methods in classes that are not `Cloneable`, or that do not call `super.clone()` |
| `java/useless-override` | Low | Methods whose body only passes the same arguments to `super` |
| `java/empty-method` | Low | Methods and blocks without code or a comment that says why (constructors, and methods of abstract classes and adapters, are left out) |
| `java/sun-package` | Medium | Imports of `sun.*` and `com.sun.*` classes that are no API |
| `java/exception-type-test` | Low | `if (e instanceof X)` in a `catch`, which another `catch` does |
| `java/error-extended` | Low | `Error` is for problems of the JVM |
| `java/array-brackets-on-name` | Info | `int a[]` instead of `int[] a` |
| `java/nested-block` | Low | Braces in a method that belong to no statement |
| `java/high-coupling` | Low (off by default) | Classes that name more types than the maximum |
| `java/missing-braces` | Low (off by default) | `if`, `else` and loops whose body is a single statement without `{}` |
| `java/comparable-without-equals` | Low (off by default) | `Comparable` classes that do not override `equals` |
| `java/constant-interface` | Low | Classes that implement it get the constants as part of their API |
| `java/gc-collect` | Low | `System.gc()` and `Runtime.gc()` |
| `java/label-in-switch` | Medium | `foo:` in a `switch`, where `case FOO:` was meant |
| `java/commented-out-code` | Low | Comments that hold Java statements instead of an explanation |
| `java/else-if-without-else` | Info (off by default) | Chains of `else if` that do not end with `else` |
| `java/for-as-while` | Low | `for (; a;)`, which is `while (a)` |
| `java/loop-counter-changed` | Low (off by default) | Assignments to the counter of a `for` loop inside it |
| `java/loop-updates-other-variable` | Medium | `for (int i = 0; i < 10; j++)`: the condition never changes |
| `java/switch-fall-through` | Medium | Cases with statements that do not end with `break`, `return`, `throw` or `continue`, nor have a comment about it |
| `java/small-switch` | Info (off by default) | `switch` with one or two cases, which `if` says more simply |
| `java/suppressed-warning` | Info (off by default) | `@SuppressWarnings` and comments with `NOSONAR`, `NOPMD` or `CHECKSTYLE:OFF` |
| `java/switch-without-default` | Low (off by default) | `switch` statements on values without a `default` |
| `java/logger-declaration` | Low (off by default) | Logger fields with other modifiers |
| `java/several-loggers` | Low | Classes with more than one logger field of the same type |
| `java/logger-of-another-class` | Low | `getLogger(B.class)` in class `A` |
| `java/octal-literal` | Medium | `010`, which is 8 |
| `java/concrete-collection-type` | Low (off by default) | Public methods that take or return `ArrayList`, `HashMap`, `HashSet` or `LinkedList` |
| `java/several-loop-exits` | Info (off by default) | Loops with more than one `break` or `continue` |
| `java/mutable-public-field` | Low | `public` fields that are not `final`, and `public static final` arrays (JPA and Jackson classes without methods are left out) |
| `java/locale-dependent-case` | Low (off by default) | `toLowerCase()` and `toUpperCase()` without a `Locale`: in Turkish, `I` becomes `ı` |
| `java/wildcard-return-type` | Low (off by default) | Public methods that return `List<?>` or `List<? extends A>` |
| `java/value-returned-at-once` | Info (off by default) | `T a = b(); return a;` |
| `java/raw-empty-collection` | Info | `Collections.EMPTY_LIST`, `EMPTY_MAP` and `EMPTY_SET` |
| `java/block-lambda` | Info (off by default) | `x -> { return x + 1; }` |
| `java/anonymous-class-as-lambda` | Info | `new Runnable() { public void run() { … } }` for the usual functional interfaces |
| `java/parenthesized-lambda-parameter` | Info (off by default) | `(x) -> x + 1` |
| `java/lambda-as-method-reference` | Info (off by default) | `x -> x.trim()` and `x -> f(x)` where a method reference does |
| `java/enum-map` | Info | `HashMap` and `HashSet` with keys of an enum of the same file: `EnumMap` and `EnumSet` are smaller and faster |
| `java/string-concatenation-in-loop` | Low | `text += …` in a loop for a `String` declared outside it |
| `java/several-declarations` | Info (off by default) | `int a, b;` |
| `java/npe-thrown` | Low | `throw new NullPointerException()` |
| `java/virtual-call-in-constructor` | Medium | Constructors that call a method of the class that subclasses may override: it runs before their fields are set |
| `java/nested-switch` | Low (off by default) | `switch` inside another |
| `java/wait-on-condition` | Medium | `condition.wait()` instead of `await()` |
| `java/overwritten-assignment` | Low | Local variables that get a value in two statements in a row, the first of which nothing reads |
| `java/redundant-tostring` | Info | `text.toString()` and `"a" + String.valueOf(b)` |
| `java/duplicate-branch` | Low | `else if` branches and cases with the same code (of two lines or more) as another |
| `java/redundant-cast` | Info | `(String) text` where the variable is declared as a `String` |
| `java/redundant-supertype` | Info | `extends Object`, and `Collection` or `Iterable` next to `List` or `Set` |
| `java/inverted-boolean-check` | Info | `!(a == b)`, which `a != b` says |
| `java/default-encoding` | Medium | `new FileReader(file)`, `new InputStreamReader(stream)`, `text.getBytes()` and `new String(bytes)` without a charset (since Java 18 the default is UTF-8), and charsets given by name |
| `java/not-serializable-field` | Low (off by default) | Fields of `Serializable` classes with a type of the same file that is not, and that are not `transient` |
| `java/several-types-in-file` | Low (off by default) | Files with more than one type at the top |
| `java/missing-serial-version` | Low (off by default) | `Serializable` classes without the field: any change makes saved objects unreadable |
| `java/inner-serializable-class` | Medium | Inner classes that are `Serializable` drag the outer object along |
| `java/undisposed-local` | Low | Streams, readers and JDBC objects closed in `finally`, or by a plain `close()` at the end, instead of try-with-resources; and ones that are never closed |
| `java/empty-class` | Low (off by default) | Classes without members, parents or annotations |
| `java/url-in-hash` | Medium | `HashMap<URL, …>`, `Set<URL>` and `url.equals(…)`: each looks the host up in DNS |
| `java/needless-constructor` | Low | `new String("a")`, `new Integer(1)`, `new Boolean(true)`, and `Integer.valueOf("1")` given to an `int` |
| `java/object-only-for-class` | Low | `new A().getClass()` |
| `java/log-and-rethrow` | Low (off by default) | `catch` blocks that both log the exception and throw: the log shows it twice |
| `java/random-double-as-int` | Info | `(int) (random.nextDouble() * 10)`, which `nextInt(10)` does |
| `java/old-date-class` | Info (off by default) | `new Date()`, `Calendar.getInstance()` and `new SimpleDateFormat(…)`, which `java.time` replaces |
| `java/identical-catches` | Low | `catch` clauses of a `try` with the same body, of a statement or more |
| `java/long-number-without-underscores` | Info (off by default) | Numbers of six digits or more without `_`, and ones with groups of different sizes |
| `java/protected-in-final` | Low | Nobody can extend the class, so `protected` only opens it to the package |
| `java/equals-not-overridden` | Medium (off by default) | Classes with fields whose parent, in the same file, has an `equals` they do not override |
| `java/non-short-circuit` | Medium | `a != null & a.b()`: the right side runs even when the left has decided |
| `java/pointless-math` | Low | `Math.abs(3)`, `Math.ceil(intValue)`, `Math.round(intValue)` and `x % 1` |
| `java/switch-instead-of-if-chain` | Info (off by default) | Four or more `else if` that compare the same variable with constants |
| `java/modulus-equality` | Medium | `x % 2 == 1` is false for negative odd numbers |
| `java/collect-with-add` | Low | `stream.forEach(list::add)`: it breaks in parallel streams |
| `java/wildcard-import` | Info (off by default) | `import java.util.*;` |
| `java/static-through-object` | Low | `Thread.currentThread().sleep(10)`: it always sleeps in the current thread; also static methods of the same file called on a variable |
| `java/catch-all` | Low (off by default) | `catch (Exception e)` that does not throw it on |
| `java/swapped-arguments` | Medium | Calls of a method of the same file that pass two variables named like its parameters, but swapped |
| `java/linear-collection-call` | Info (off by default) | `list.contains`, `list.indexOf` and `list.remove(object)` in a loop: each looks at all elements |
| `java/wait-without-loop` | Medium | `wait()` and `condition.await()` that are not in a `while`: threads also wake up without a reason |
| `java/missing-diamond` | Info | `List<String> a = new ArrayList<String>()`, where `<>` is enough |
| `java/boolean-parameter` | Info (off by default) | Public methods whose body is an `if` on a boolean parameter |
| `java/delete-on-exit` | Low | `file.deleteOnExit()`: the paths pile up in memory, and nothing is deleted after a crash |
| `java/could-be-static` | Low (off by default) | Private methods that use no member of the object |
| `java/redundant-modifier` | Info | `public` and `abstract` in interfaces, `static` on nested enums, records and interfaces, and `final` on methods of final classes |
| `java/exposed-array` | Low (off by default) | Public getters that return a private array field |
| `java/shadowed-parent-field` | Low | Fields with the name of a (not private) field of a parent, or of the class around it, in the same file |
| `java/thread-as-runnable` | Low | `new Thread(new Thread())` and `executor.submit(thread)`: only its `run` is used |
| `java/utility-class-created` | Low | `new Util()` where all methods of `Util`, in the same file, are static |
| `java/synchronized-on-lock` | Medium | `synchronized (lock)` for a `java.util.concurrent` lock: code that calls `lock()` does not wait for it |
| `java/unsafe-lazy-field` | Medium | `if (instance == null) { instance = new A(); }` for a static field in a method that is not `synchronized` |
| `java/null-boolean` | Low | `return null` where callers write `if (f())` |
| `java/log-template-not-constant` | Low (off by default) | Logger calls with `+` or `String.format` in the message |
| `java/synchronized-read-object` | Low | `readObject` is called by one thread, for an object no other has |
| `java/misleading-indentation` | Medium | After an `if` or loop without braces, a line with the same indentation as its body; and a body on the next line that is not indented |
| `java/index-of-positive` | Medium | `text.indexOf("a") > 0` misses a match at the start |
| `java/thread-started-in-constructor` | Medium | `thread.start()` in a constructor: the thread can see the object before it is complete |
| `java/inner-class-could-be-static` | Low (off by default) | Inner classes that name no member of the class around them: each object keeps the outer one alive |
| `java/static-written-by-instance` | Medium | Methods and constructors that are not static but assign a static field of the class |
| `java/assertion-without-message` | Info (off by default) | JUnit assertions without a text for when they fail |
| `java/useless-catch` | Low | `catch (E e) { throw e; }` as the last of a `try` |
| `java/key-set-lookup` | Low | `for (K k : map.keySet()) { map.get(k) }` |
| `java/unicode-escape` | Info (off by default) | `\u00e9` in a text, for letters that readers can see |
| `java/reflection-of-private-members` | Low (off by default) | `setAccessible(true)` on fields and methods found by reflection |
| `java/array-copied-by-loop` | Info | `for (int i…) { b[i] = a[i]; }` and `for (x : a) { list.add(x); }` |
| `java/thread-group` | Low | `ThreadGroup` methods are unsafe or do nothing |
| `java/concatenation-in-append` | Info | `builder.append("a" + b)`: it makes a text only to copy it |
| `java/default-field-initializer` | Info | `private int a = 0;`, `private String b = null;` |
| `java/unused-stringbuilder` | Low | Local `StringBuilder` and collection variables that only get `append`, `add` or `put` |
| `java/mutable-enum` | Low | Public fields and setters of enums: all code shares the values |
| `java/nested-ternary` | Low (off by default) | `a ? b : c ? d : e` |
| `java/this-escapes-constructor` | Medium (off by default) | Constructors that pass `this` to other code before they are done |
| `java/constant-method` | Info (off by default) | Methods without parameters whose body is `return` with a number or text |
| `java/optional-parameter` | Low (off by default) | `Optional` parameters: callers may still pass `null`, and have to wrap every value |
| `java/redundant-jump` | Info | `return;` as the last statement of a method, and `continue;` as the last of a loop |
| `java/boxed-array-stream` | Info | `Arrays.asList(array).stream()`, which `Arrays.stream(array)` does |
| `java/stream-for-each` | Info | `list.stream().forEach(…)` |
| `java/raw-type` | Low | `List a` and `new ArrayList()` for the collections of `java.util` |
| `java/stream-peek` | Low (off by default) | `peek` in a stream: it may be skipped, as for `count()` |
| `java/redundant-varargs-array` | Info | `Arrays.asList(new String[] { "a" })`, `String.format("…", new Object[] { a })` |
| `java/joined-conditionals` | Medium | `} if (b) {`, where an `else` may be missing |
| `java/roundabout-stream` | Low | `filter(…).findFirst().isPresent()`, `filter(…).count() > 0`, `!anyMatch(x -> !…)`, `map(x -> x)` and `collect(counting())` |
| `java/file-delete` | Low | `file.delete()` as a statement: it only returns `false` |
| `java/thread-local-initial-value` | Info | `new ThreadLocal<>() { initialValue() … }` |
| `java/redundant-close` | Info | `a.close()` for a resource of the `try` around it |
| `java/identical-methods` | Low | Methods of a class with the same code, of three lines or more |
| `java/null-check-with-instanceof` | Info | `a != null && a instanceof B`: `null` is no instance of anything |
| `java/assert-on-argument` | Low | `assert a != null` for a parameter of a public method: without `-ea` it does nothing |
| `java/hex-without-padding` | Medium | `Integer.toHexString(b & 0xff)`: a byte under 16 gives one digit |
| `java/request-mapping-variant` | Info | `@RequestMapping(method = RequestMethod.GET)`, which `@GetMapping` says |
| `java/default-case-in-the-middle` | Low | A `default` that is neither first nor last |
| `java/enum-equals` | Info (off by default) | `Color.RED.equals(a)` for an enum of the same file |
| `java/substring-before-search` | Info | `text.substring(3).startsWith("a")`, which `startsWith("a", 3)` does |
| `java/nullable-primitive` | Low | `@Nullable int`: it is never `null` |
| `java/guava-instead-of-java` | Info (off by default) | Imports of Guava's `Optional`, `Function`, `Predicate`, `Supplier`, `Charsets` and `Objects` |
| `java/jdbc-driver-loading` | Info | `Class.forName("com.mysql.jdbc.Driver")`: drivers register themselves |
| `java/final-type-bound` | Low | `<T extends String>` and `List<? extends Integer>` |
| `java/type-parameter-shadowed` | Low | `<T>` on a method of a class with its own `T` |
| `java/remove-in-loop` | Medium | `for (int i = 0; i < list.size(); i++) { list.remove(i); }`: the next element is skipped |
| `java/public-abstract-constructor` | Info | Only subclasses can call it |
| `java/pattern-matching-instanceof` | Info (off by default) | `if (a instanceof B) { B b = (B) a; }`, which `a instanceof B b` does |
| `java/class-is-instance` | Info | `A.class.isInstance(b)` |
| `java/stream-to-list` | Info (off by default) | `collect(Collectors.toUnmodifiableList())`, which `toList()` does since Java 16 |
| `java/redundant-record-member` | Info | Accessors that only return the component, and canonical constructors that only assign |
| `java/record-getter` | Medium | `getB()` in a record with a component `b`: callers use both |
| `java/field-injection` | Low (off by default) | `@Autowired`, `@Inject` or `@Resource` fields: tests cannot pass their own |
| `java/proxied-self-call` | Medium | Calls of an `@Transactional`, `@Async` or `@Cacheable` method of the same class: the annotation does nothing |
| `java/optional-primitive-parameter` | Medium | `@RequestParam(required = false) int page`: a request without it fails |
| `java/redundant-response-body` | Info | `@RestController` already adds it |
| `java/rest-controller` | Info | `@Controller` with `@ResponseBody` on the class, or on all its routes |
| `java/redundant-autowired` | Info | Spring uses the only constructor without it |
| `java/generic-component` | Info (off by default) | Classes named `…Service`, `…Repository` or `…Controller` with `@Component` |
| `java/injected-static-field` | High | `@Autowired`, `@Value` and `@Inject` on `static` fields: Spring leaves them `null` |
| `java/cacheable-and-cache-put` | Medium | One skips the method, the other always runs it |
| `java/cache-on-interface` | Medium | `@Cacheable` on interface methods only works with some proxies |
| `java/init-binder-result` | Medium | Spring refuses `@InitBinder` methods with a result |
| `java/page-without-pageable` | High | Repository methods that return `Page` or `Slice` without a `Pageable` parameter: the application does not start |
| `java/eager-fetch` | Low (off by default) | `fetch = FetchType.EAGER` |
| `java/one-to-many-without-owner` | Low | JPA then makes a table between the two |
| `java/select-all` | Info (off by default) | Constant SQL that asks for all columns |
| `java/prepared-statement-in-loop` | Low | `prepareStatement` with constant SQL in a loop |
| `java/lowercase-long-suffix` | Low | `10l`, which looks like 101 |
| `java/increment-in-expression` | Low (off by default) | `a[i++]` and `f(--b)` |
| `java/loop-ends-on-equality` | Low | `for (…; i != 10; i += 3)`: it can step over the end |
| `java/hand-written-constant` | Low | `3.14159` and `2.71828`, which `Math.PI` and `Math.E` give exactly |
| `java/same-call-in-both-branches` | Info (off by default) | `a ? f(b) : f(c)`, which `f(a ? b : c)` says |
| `java/float-from-double` | Info | `(float) 1.5`, which `1.5f` says |
| `java/null-safe-equals` | Info (off by default) | `a == null ? b == null : a.equals(b)` |
| `java/collections-sort` | Info (off by default) | `Collections.sort(list)`, which `list.sort(null)` or `list.sort(comparator)` does |
| `java/format-without-values` | Low | `String.format("text")` and `printf` or `log.info(String.format(…))` where nothing is filled in |
| `java/optional-of-collection` | Low | `Optional<List<A>>`: an empty list already says there is nothing |
| `java/negated-ternary` | Info (off by default) | `!a ? b : c`, which `a ? c : b` says |
| `java/field-could-be-final` | Info (off by default) | Private fields set only where they are declared or in the constructor, without `final` |
| `java/array-shorthand` | Info (off by default) | `int[] a = new int[] { 1 }` |
| `java/redundant-qualified-this` | Info (off by default) | `A.this.b` directly in class `A` |
| `java/list-replaced-by-index` | Low | `for (int i…) { list.set(i, f(list.get(i))); }`, which `replaceAll` does |
| `java/manual-clamp` | Info (off by default) | `Math.max(low, Math.min(high, x))`, which `Math.clamp` does since Java 21 |
| `java/main-not-started` | Low | `main` methods that miss `public`, `static` or `String[]` next to one that has them, or that throw |
| `java/ignored-pool-maximum` | Low | `ScheduledThreadPoolExecutor.setMaximumPoolSize` does nothing: its queue has no limit |
| `java/float-counter` | Low | `++` on a `float` or `double` |
| `java/regex-as-text` | Medium | `"a.b".split(".")` and `replaceAll(".", "")`: the dot is any character, so nothing is left |
| `java/wait-with-two-locks` | Medium | `wait` gives back one lock and keeps the other: who should wake it up may wait for that one |
| `java/assertion-on-empty` | Low | `assertThat(list).allMatch(…)` and `doesNotContain(…)` without a check that there is something in it |
| `java/consumer-without-assertion` | Medium | `satisfies(a -> a.isOpen())`: the result of the lambda is thrown away |
| `java/value-type-identity` | Medium | `==` on `LocalDate`, `Instant`, `Optional` and other value types asks whether it is the same object, not the same value |
| `java/float-order-by-subtraction` | Medium | `return (int) (a - b)` in a comparator: a difference below 1 becomes 0, so the values count as equal |
| `java/equals-mixes-fields` | High | `a == other.b` in `equals`, next to a field `a` in both |
| `java/hash-of-uncompared-field` | High | Two equal objects then have different hash codes, so sets and maps do not find them |
| `java/duplicate-data-provider` | Medium | Two TestNG `@DataProvider` methods of a class with the same name: only one is used |
| `java/duration-get-unit` | Medium | `duration.get(ChronoUnit.MINUTES)` throws: only `SECONDS` and `NANOS` work |
| `java/not-a-comparator` | High | `sorted(Math::max)` and `sort(Integer::sum)` compile, but give an order that makes no sense |
| `java/constant-instance-field` | Info | `final` fields with a constant value that are not `static` |
| `java/enumeration-implemented` | Info | `Iterator` does the same, with shorter names and a place in every loop |
| `java/missing-javadoc` | Info (off by default) | Public types, and public methods that do not override, without a `/** … */` comment |
| `java/member-order` | Info (off by default) | Fields after constructors, and constructors after methods |
| `java/default-package` | Low | Classes in packages cannot import it, and frameworks do not find it |
| `java/field-as-local` | Low | Private fields that one method uses, and always sets before it reads them |
| `java/abstract-class-as-interface` | Info (off by default) | An interface says the same and can be added to any class |
| `java/field-named-like-class` | Info | `class Address { String address; }`: which of the two does the code mean? |
| `java/package-private-field` | Info (off by default) | Fields that every class of the package can change, perhaps by accident |
| `java/useless-transient` | Info | Classes without a superclass or an interface are not `Serializable`, so the word does nothing |
| `java/result-set-is-last` | Low | Drivers need not support it, and some read the next row to know: use the answer of `next()` |
| `java/control-character-in-literal` | Low | Tabs, zero-width spaces and other characters in a literal that nobody can see |
| `java/long-inner-class` | Info (off by default) | Inner classes with more lines than the maximum |
| `java/unextendable-class-not-final` | Info | Nobody outside can derive from it: `final` says so |
| `java/too-many-static-imports` | Info (off by default) | More static imports than the maximum: readers cannot tell where a name comes from |
| `java/test-class-naming` | Info (off by default) | Classes with tests whose name does not start or end with `Test`, `Tests`, `TestCase` or `IT`: Maven does not run them |
| `java/test-method-naming` | Info (off by default) | Test methods whose name starts with a capital, or has `_` in it |
| `java/private-request-mapping` | Medium | Spring calls it on its proxy, on which the injected fields are `null` |
| `java/boxed-functional-interface` | Info | `Function<A, Boolean>`, `Supplier<Integer>` and `BinaryOperator<Integer>`, where `Predicate`, `IntSupplier` and `IntBinaryOperator` make no objects |
| `java/byte-by-byte-stream` | Low | Subclasses of `OutputStream`, `InputStream` and their filters that write `write(int)` or `read()` and not the method for arrays |
| `java/equals-parameter-not-null` | Low | `equals(@Nonnull Object o)`: the contract says that `equals(null)` is `false` |
| `java/constructor-takes-key` | Low | `map.computeIfAbsent(id, ArrayList::new)` with a number as the key makes a list with that many places |
| `java/boxed-boolean-condition` | Low | `if (flag)` with a `Boolean` that can be `null` throws a `NullPointerException` |
| `java/needless-text-block` | Info | `"""…"""` for a single line without quotes in it, and `\"` or `\n` in one, which can be written as they are |
| `java/junit4-test` | Info (off by default) | Files that import `org.junit.Test`: JUnit 5 has parameters, nested classes and its own assertions |
| `java/assertions-to-chain` | Info | `assertThat(a).isNotNull(); assertThat(a).hasSize(1);`, where one chain says it |
| `java/thrown-by-alone` | Low | Any exception passes, even a `NullPointerException` of the test itself |
| `java/concatenated-lines` | Info | `"a\n" + "b\n"`: a text block (Java 15) shows the text as it is |
| `java/needless-switch-block` | Info | `case A -> { yield 1; }` and `case A -> { f(); break; }`, where the arrow says it |
| `java/class-as-record` | Info (off by default) | Final classes with only private final fields, one constructor that sets them all, and getters |
| `java/stacked-case-labels` | Info (off by default) | `case 1: case 2:`, where `case 1, 2:` says it (Java 14) |
| `java/repeated-type` | Info (off by default) | `Order order = new Order()`, where `var` says it once (Java 10) |
| `java/redundant-permits` | Info | A `sealed` type whose subclasses are all in the same file needs no `permits` |
| `java/collection-sized-by-elements` | Info (off by default) | `new HashMap<>(list.size())` grows before all are in: it is full at three quarters. `HashMap.newHashMap(n)` (Java 19) is not |
| `java/bean-naming` | Info (off by default) | `@Component("my-bean")`, `@Service("MyBean")` and `@Qualifier("my.bean")` |
| `java/dirties-context-mode` | Low | `methodMode` on a class and `classMode` on a method do nothing |
| `java/comment-with-extra-slashes` | Info | `/// text`: Java 23 reads it as Markdown documentation |
| `java/scoped-value-dropped` | Medium | It gives back a carrier; without `run` or `call` nothing happens |
| `java/dangling-javadoc` | Info | `/** … */` comments inside a method, or before another one: `javadoc` drops them |
| `java/now-without-zone` | Info (off by default) | `LocalDate.now()` takes the zone of the computer; `now(zone)` or `now(clock)` says which, and can be tested |
| `java/month-as-number` | Info (off by default) | `LocalDate.of(2026, 3, 4)`: is it March or April? `Month.MARCH` says it |
| `java/roundabout-now` | Info | `new Date(System.currentTimeMillis())` and `Instant.ofEpochMilli(System.currentTimeMillis())`, where `new Date()` and `Instant.now()` say it |
| `java/mock-in-then-return` | Info | `when(a.b()).thenReturn(mock(B.class))`: when the mock is itself stubbed there, Mockito throws `UnfinishedStubbingException` |
| `java/octal-escape-before-digit` | Low | `"\128"` is the character `\12` and then an 8 |
| `java/static-lock-for-instance` | Low | `synchronized` on a `static` lock around fields of one object: all objects wait for each other |
| `java/magic-number` | Info (off by default) | Numbers other than -1, 0, 1, 2, 10 and 100 in the middle of the code, where a constant would say what they mean |
| `java/hardcoded-uri` | Info (off by default) | `http://…`, `C:\…` and `/home/…` in a text: it differs between computers and environments |
