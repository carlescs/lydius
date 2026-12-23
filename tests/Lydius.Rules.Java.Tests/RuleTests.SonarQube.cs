namespace Lydius.Rules.Java.Tests;

/// <summary>Cases for the rules that cover the SonarQube rules Lydius lacked (ADR 0079).</summary>
public sealed partial class RuleTests
{
    private static readonly (string Rule, string[] Snippets)[] SonarQubePositives =
    [
        ("java/finalize-called",
        [
            "{ a.finalize(); }",
        ]),

        ("java/jump-in-finally",
        [
            "int f() { try { g(); } finally { return 1; } }",
        ]),

        ("java/wrong-finalize-signature",
        [
            "public int finalize(int a) { return a; }",
        ]),

        ("java/equals-parameter-type",
        [
            "class A { public boolean equals(A other) { return true; } }",
        ]),

        ("java/equals-without-hashcode",
        [
            "class A { public boolean equals(Object o) { return true; } }",
        ]),

        ("java/thread-run-called",
        [
            "{ Thread t = new Thread(r); t.run(); }",
        ]),

        ("java/misspelled-object-method",
        [
            "public int hashcode() { return 1; }",
        ]),

        ("java/parameter-overwritten",
        [
            "void f(int a) { a = 3; g(a); }",
        ]),

        ("java/float-equality",
        [
            "boolean f(double a, double b) { return a + b == 0.3; }",
        ]),

        ("java/stringbuilder-from-char",
        [
            "Object f() { return new StringBuilder('a'); }",
        ]),

        ("java/self-assignment",
        [
            "void f(int a) { a = a; }",
        ]),

        ("java/single-iteration-loop",
        [
            "int f() { while (a) { g(); return 1; } }",
        ]),

        ("java/identical-operands",
        [
            "boolean f(int a) { return a > 1 && a > 1; }",
            "boolean f(String a) { return a.equals(a); }",
        ]),

        ("java/next-in-has-next",
        [
            "public boolean hasNext() { return next() != null; }",
        ]),

        ("java/lock-on-value",
        [
            "private final Integer a = 1; void f() { synchronized (a) { g(); } }",
        ]),

        ("java/repeated-condition",
        [
            "void f(int a) { if (a == 1) { g(); } else if (a == 1) { h(); } }",
        ]),

        ("java/class-compared-by-name",
        [
            """boolean f(Object a) { return a.getClass().getName().equals("b.C"); }""",
        ]),

        ("java/externalizable-without-constructor",
        [
            "class A implements Externalizable { A(int a) { } }",
        ]),

        ("java/wrong-serialization-signature",
        [
            "class A implements Serializable { public void readObject(ObjectInputStream in) { } }",
        ]),

        ("java/unchecked-equals-cast",
        [
            "class A { public boolean equals(Object o) { A a = (A) o; return a.b == b; } }",
        ]),

        ("java/invalid-date-value",
        [
            "Object f() { return LocalDate.of(2024, 13, 1); }",
        ]),

        ("java/bigdecimal-from-double",
        [
            "Object f() { return new BigDecimal(0.1); }",
        ]),

        ("java/collection-passed-to-itself",
        [
            "void f(List<String> a) { a.addAll(a); }",
        ]),

        ("java/array-tostring",
        [
            "String f(int[] a) { return a.toString(); }",
        ]),

        ("java/random-not-reused",
        [
            "int f() { return new Random().nextInt(); }",
        ]),

        ("java/pointless-string-operation",
        [
            """String f(String a) { return a.replace("b", "b"); }""",
        ]),

        ("java/scheduled-pool-without-threads",
        [
            "Object f() { return new ScheduledThreadPoolExecutor(0); }",
        ]),

        ("java/useless-increment",
        [
            "int f(int i) { return i++; }",
            "void f(int i) { i = i++; }",
        ]),

        ("java/thread-without-run",
        [
            "class A extends Thread { void f() { } }",
            "Object f() { return new Thread(); }",
        ]),

        ("java/interrupt-swallowed",
        [
            "{ try { a.wait(); } catch (InterruptedException e) { log(e); } }",
        ]),

        ("java/finalizers-on-exit",
        [
            "{ System.runFinalizersOnExit(true); }",
        ]),

        ("java/unnecessary-boxing",
        [
            "int f(int a) { return Integer.valueOf(a).intValue(); }",
        ]),

        ("java/mixed-boxes-in-ternary",
        [
            "Object f(boolean c, Integer a, Double b) { return c ? a : b; }",
        ]),

        ("java/unrelated-equals",
        [
            "boolean f(String a, Integer b) { return a.equals(b); }",
            "boolean f(String a) { return a.equals(null); }",
        ]),

        ("java/asymmetric-equals",
        [
            "class A { public boolean equals(Object o) { return o.getClass() == A.class; } }",
        ]),

        ("java/float-math",
        [
            "void f(float a, float b) { double c = a + b; }",
        ]),

        ("java/compare-to-min-value",
        [
            "public int compareTo(A o) { return Integer.MIN_VALUE; }",
        ]),

        ("java/double-checked-locking",
        [
            "private static A a; static A f() { if (a == null) { synchronized (B.class) { if (a == null) { a = new A(); } } } return a; }",
        ]),

        ("java/wrong-collection-argument",
        [
            "boolean f(Set<Long> a) { return a.contains(1); }",
        ]),

        ("java/useless-shift",
        [
            "long f(int a) { return a << 32; }",
        ]),

        ("java/cast-after-operation",
        [
            "void f(int days) { long ms = days * 86400000; }",
            "double f(int a) { return a / 2; }",
        ]),

        ("java/compare-result-checked-for-one",
        [
            "boolean f(String a, String b) { return a.compareTo(b) == 1; }",
        ]),

        ("java/ignored-result",
        [
            "void f(String a) { a.trim(); }",
        ]),

        ("java/atomic-equals",
        [
            "boolean f(AtomicInteger a, AtomicInteger b) { return a.equals(b); }",
        ]),

        ("java/null-from-tostring",
        [
            "public String toString() { return null; }",
        ]),

        ("java/mutable-servlet-field",
        [
            """class A extends HttpServlet { private String user; protected void doGet(HttpServletRequest q, HttpServletResponse r) { user = q.getParameter("u"); } }""",
        ]),

        ("java/proxied-method-not-public",
        [
            "@Transactional private void f() { g(); }",
        ]),

        ("java/thread-as-monitor",
        [
            "void f(Thread t) throws Exception { t.wait(); }",
        ]),

        ("java/loop-in-wrong-direction",
        [
            "{ for (int i = 0; i < 10; i--) { g(i); } }",
        ]),

        ("java/loop-never-runs",
        [
            "{ for (int i = 10; i < 10; i++) { g(i); } }",
        ]),

        ("java/next-without-exception",
        [
            "class A implements Iterator<String> { public boolean hasNext() { return i < 3; } public String next() { return a[i++]; } }",
        ]),

        ("java/wait-without-lock",
        [
            "void f() { notifyAll(); }",
        ]),

        ("java/invalid-format-string",
        [
            """String f(String a) { return String.format("%s %s", a); }""",
        ]),

        ("java/sleep-with-lock",
        [
            "synchronized void f() throws Exception { Thread.sleep(10); }",
        ]),

        ("java/lock-on-changing-field",
        [
            "private Object a = new Object(); void f() { synchronized (a) { g(); } }",
        ]),

        ("java/notify-instead-of-notify-all",
        [
            "synchronized void f() { notify(); }",
        ]),

        ("java/ignored-read",
        [
            "void f(InputStream a, byte[] b) throws IOException { a.read(b); }",
        ]),

        ("java/abs-of-hash",
        [
            "int f(Object a) { return Math.abs(a.hashCode()); }",
        ]),

        ("java/sql-index-zero",
        [
            "String f(ResultSet a) throws Exception { return a.getString(0); }",
            """void f(Connection c) throws Exception { PreparedStatement p = c.prepareStatement("SELECT a FROM b WHERE c = ?"); p.setInt(2, 1); }""",
        ]),

        ("java/reversed-operator",
        [
            "void f(int a) { a =+ 1; }",
        ]),

        ("java/repeated-prefix-operator",
        [
            "boolean f(boolean a) { return !!a; }",
        ]),

        ("java/optional-null",
        [
            "Optional<String> f() { return null; }",
        ]),

        ("java/shared-formatter",
        [
            """private static final SimpleDateFormat A = new SimpleDateFormat("yyyy");""",
        ]),

        ("java/half-synchronized-property",
        [
            "private int a; public synchronized void setA(int v) { a = v; } public int getA() { return a; }",
        ]),

        ("java/untyped-to-array",
        [
            "String[] f(List<String> a) { return (String[]) a.toArray(); }",
        ]),

        ("java/signed-byte-in-shift",
        [
            "int f(byte[] a) { return (a[0] & 0xff) << 8 | a[1]; }",
        ]),

        ("java/volatile-reference",
        [
            "private volatile int[] a;",
        ]),

        ("java/volatile-increment",
        [
            "private volatile int a; void f() { a++; }",
        ]),

        ("java/assert-with-side-effect",
        [
            """void f(List<String> a) { assert a.remove("b"); }""",
        ]),

        ("java/double-brace-initialization",
        [
            """Object f() { return new HashMap<String, String>() {{ put("a", "b"); }}; }""",
        ]),

        ("java/same-branches",
        [
            "{ if (a) { f(); } else { f(); } }",
        ]),

        ("java/pointless-size-check",
        [
            "boolean f(List<String> a) { return a.size() >= 0; }",
        ]),

        ("java/exception-not-thrown",
        [
            """{ if (a) { new IllegalStateException("b"); } }""",
        ]),

        ("java/week-year-format",
        [
            """Object f() { return new SimpleDateFormat("dd/MM/YYYY"); }""",
        ]),

        ("java/map-value-replaced",
        [
            """void f(Map<String, String> a) { a.put("b", "c"); a.put("b", "d"); }""",
        ]),

        ("java/accessor-of-another-field",
        [
            "private int a; private int b; int getA() { return b; }",
        ]),

        ("java/iterator-returns-this",
        [
            "class A implements Iterable<String>, Iterator<String> { public Iterator<String> iterator() { return this; } }",
        ]),

        ("java/compare-to-overloaded",
        [
            "class A implements Comparable<A> { public int compareTo(A o) { return 1; } public int compareTo(String o) { return 1; } }",
        ]),

        ("java/read-returns-signed-byte",
        [
            "private byte[] a; public int read() { return a[i++]; }",
        ]),

        ("java/reference-equality",
        [
            "boolean f(String a, String b) { return a == b; }",
            """boolean f(String a) { return a != "b"; }""",
        ]),

        ("java/thread-local-not-removed",
        [
            "private static final ThreadLocal<String> A = new ThreadLocal<>();",
        ]),

        ("java/computeifabsent-null",
        [
            """void f(Map<String, String> a) { a.computeIfAbsent("b", k -> null); }""",
        ]),

        ("java/record-with-array",
        [
            "record A(int[] b) { }",
        ]),

        ("java/record-serialization-ignored",
        [
            "record A(int b) implements Serializable { private static final long serialVersionUID = 0L; }",
        ]),

        ("java/virtual-thread-settings",
        [
            "{ Thread t = Thread.ofVirtual().start(r); t.setPriority(3); }",
        ]),

        ("java/clamp-range",
        [
            "long f(long a) { return Math.clamp(a, 10, 1); }",
        ]),

        ("java/incompatible-mask",
        [
            "boolean f(int a) { return (a & 1) == 2; }",
        ]),

        ("java/zero-mask",
        [
            "int f(int a) { return a & 0; }",
        ]),

        ("java/unsupported-time-unit",
        [
            "Object f(Instant a) { return a.plus(1, ChronoUnit.MONTHS); }",
        ]),

        ("java/nan-comparison",
        [
            "boolean f(double a) { return a == Double.NaN; }",
        ]),

        ("java/bigdecimal-equals",
        [
            "boolean f(BigDecimal a, BigDecimal b) { return a.equals(b); }",
        ]),

        ("java/dot-as-regex",
        [
            """String[] f(String a) { return a.split("."); }""",
        ]),

        ("java/subtraction-in-comparator",
        [
            "class A implements Comparable<A> { public int compareTo(A o) { return b - o.b; } }",
        ]),

        ("java/duplicate-in-immutable-collection",
        [
            """Object f() { return Map.of("a", 1, "a", 2); }""",
        ]),

        ("java/time-zone-by-text",
        [
            """Object f() { return TimeZone.getTimeZone("Madrid"); }""",
        ]),

        ("java/content-equals",
        [
            "boolean f(String a, StringBuilder b) { return a.equals(b); }",
        ]),

        ("java/identity-map-with-boxes",
        [
            "private final Map<Integer, String> a = new IdentityHashMap<>();",
        ]),

        ("java/message-digest-field",
        [
            "private static final MessageDigest A = create();",
        ]),

        ("java/get-instance-makes-new",
        [
            "static A getInstance() { return new A(); }",
        ]),

        ("java/read-cast-before-check",
        [
            "byte f(InputStream a) throws IOException { return (byte) a.read(); }",
        ]),

        ("java/seconds-as-timestamp",
        [
            "int f() { return (int) System.currentTimeMillis(); }",
            "Object f(int seconds) { return new Date(seconds * 1000); }",
        ]),

        ("java/scheduled-with-parameters",
        [
            "@Scheduled(fixedRate = 10) void f(int a) { }",
        ]),

        ("java/event-listener-parameters",
        [
            "@EventListener void f(A a, B b) { }",
        ]),

        ("java/async-result",
        [
            """@Async public String f() { return "a"; }""",
        ]),

        ("java/async-in-configuration",
        [
            "@Configuration class A { @Async public void f() { } }",
        ]),

        ("java/several-autowired-constructors",
        [
            "class A { @Autowired A(B b) { } @Autowired A(C c) { } }",
        ]),

        ("java/qualifier-on-bean",
        [
            """@Bean @Qualifier("b") public A f() { return new A(); }""",
        ]),

        ("java/path-variable-mismatch",
        [
            """@GetMapping("/a/{b}") String f(@PathVariable String id) { return id; }""",
        ]),

        ("java/invalid-spel",
        [
            """@Value("${a.b") private String c;""",
        ]),

        ("java/value-without-expression",
        [
            """@Value("app.name") private String c;""",
        ]),

        ("java/final-configuration",
        [
            "@Configuration final class A { }",
        ]),

        ("java/final-entity",
        [
            "@Entity final class A { }",
        ]),

        ("java/merge-result-ignored",
        [
            "private EntityManager em; void f(A a) { em.merge(a); a.setB(1); }",
        ]),

        ("java/constraint-on-static",
        [
            "import javax.validation.constraints.NotNull; class A { @NotNull static String b; }",
        ]),

        ("java/mixed-persistence-annotations",
        [
            "@Entity class A { @Id private long id; @Column public String getB() { return b; } }",
        ]),

        ("java/default-package-scan",
        [
            "import org.springframework.boot.autoconfigure.SpringBootApplication; @SpringBootApplication class A { }",
        ]),

        ("java/scoped-controller",
        [
            """@Controller @Scope("prototype") class A { }""",
        ]),

        ("java/lost-session-attributes",
        [
            """@Controller @SessionAttributes("a") class A { void f() { } }""",
        ]),

        ("java/not-serializable-in-session",
        [
            """class A { void f(HttpSession s) { s.setAttribute("b", new B()); } static class B { } }""",
        ]),

        ("java/reflection-of-source-annotation",
        [
            "boolean f(Class<?> a) { return a.isAnnotationPresent(Override.class); }",
        ]),

        ("java/changing-set-in-hash",
        [
            "class A { Set<B> a = new HashSet<>(); static class B { public boolean equals(Object o) { return true; } } }",
        ]),

        ("java/synchronized-dropped-in-override",
        [
            "class A { static class B { synchronized void f() { } } static class C extends B { void f() { g(); } } }",
        ]),

        ("java/subclass-used-while-loading",
        [
            "class A { static final A B = new C(); static class C extends A { } }",
        ]),

        ("java/insecure-cookie",
        [
            """void f(HttpServletResponse r) { Cookie c = new Cookie("a", b); r.addCookie(c); }""",
            "void f(Cookie c) { c.setSecure(false); }",
        ]),

        ("java/predictable-seed",
        [
            """{ SecureRandom r = new SecureRandom("abc".getBytes()); }""",
            "{ SecureRandom r = new SecureRandom(); r.setSeed(123L); }",
        ]),

        ("java/predictable-iv",
        [
            "import javax.crypto.spec.*; class A { Object f() { return new IvParameterSpec(new byte[16]); } }",
        ]),

        ("java/weak-password-hashing",
        [
            "import javax.crypto.spec.PBEKeySpec; class A { Object f(char[] p, byte[] salt) { return new PBEKeySpec(p, salt, 1000, 256); } }",
            "class A { Object f() { return NoOpPasswordEncoder.getInstance(); } }",
        ]),

        ("java/weak-crypto-key",
        [
            """import java.security.*; class A { void f() throws Exception { KeyPairGenerator g = KeyPairGenerator.getInstance("RSA"); g.initialize(1024); } }""",
        ]),

        ("java/weak-tls-protocol",
        [
            """import javax.net.ssl.SSLContext; class A { Object f() throws Exception { return SSLContext.getInstance("TLSv1"); } }""",
        ]),

        ("java/unauthenticated-ldap",
        [
            """void f(Hashtable<String, String> e) { e.put(Context.SECURITY_AUTHENTICATION, "none"); }""",
        ]),

        ("java/ldap-object-deserialization",
        [
            "void f(SearchControls c) { c.setReturningObjFlag(true); }",
        ]),

        ("java/csrf-disabled",
        [
            "void f(HttpSecurity h) throws Exception { h.csrf().disable(); }",
            "void f(HttpSecurity h) throws Exception { h.csrf(c -> c.disable()); }",
        ]),

        ("java/debug-in-production",
        [
            "{ try { f(); } catch (IOException e) { e.printStackTrace(); } }",
        ]),

        ("java/unsafe-jackson-typing",
        [
            "void f(ObjectMapper m) { m.enableDefaultTyping(); }",
        ]),

        ("java/bean-population",
        [
            "void f(HttpServletRequest q, A a) throws Exception { BeanUtils.populate(a, q.getParameterMap()); }",
        ]),

        ("java/unreachable-security-rule",
        [
            """void f(HttpSecurity h) { h.authorizeRequests().antMatchers("/admin/**").permitAll().antMatchers("/admin/users").authenticated(); }""",
        ]),

        ("java/entity-as-request-body",
        [
            """class A { @PostMapping("/a") void f(@RequestBody B b) { } @Entity static class B { } }""",
        ]),

        ("java/permissive-cors",
        [
            """void f(HttpServletResponse r) { r.setHeader("Access-Control-Allow-Origin", "*"); }""",
            "@CrossOrigin class A { }",
        ]),

        ("java/template-escaping-disabled",
        [
            "Object f() { return Mustache.compiler().escapeHTML(false); }",
        ]),

        ("java/unsafe-activemq",
        [
            "void f(ActiveMQConnectionFactory a) { a.setTrustAllPackages(true); }",
        ]),

        ("java/cleartext-protocol",
        [
            """Object f() throws Exception { return new URL("http://api.shop.test/v1"); }""",
        ]),

        ("java/public-writable-directory",
        [
            """Object f() { return new File("/tmp/a.txt"); }""",
        ]),

        ("java/insecure-temp-file",
        [
            """void f() throws IOException { File a = File.createTempFile("b", ""); a.delete(); a.mkdir(); }""",
        ]),

        ("java/world-accessible-file",
        [
            "void f(File a) { a.setWritable(true, false); }",
            """Object f() { return PosixFilePermissions.fromString("rwxrwxrwx"); }""",
        ]),

        ("java/jwt-validation-disabled",
        [
            "Object f(String t) { return Jwts.parser().setSigningKey(k).build().parse(t); }",
        ]),

        ("java/saml-comments",
        [
            "void f(BasicParserPool p) { p.setIgnoreComments(false); }",
        ]),

        ("java/version-disclosure",
        [
            """void f(HttpServletResponse r) { r.setHeader("X-Powered-By", "a 1.0"); }""",
        ]),

        ("java/request-size-limit-disabled",
        [
            "void f(CommonsMultipartResolver r) { r.setMaxUploadSize(-1); }",
        ]),

        ("java/user-enumeration",
        [
            "void f(DaoAuthenticationProvider p) { p.setHideUserNotFoundExceptions(false); }",
        ]),

        ("java/access-decision-always-granted",
        [
            "public boolean hasPermission(Authentication a, Object b, Object c) { return true; }",
        ]),

        ("java/session-fixation",
        [
            "void f(HttpSecurity h) throws Exception { h.sessionManagement().sessionFixation().none(); }",
        ]),

        ("java/xmlrpc-extensions",
        [
            "void f(XmlRpcServerConfigImpl c) { c.setEnabledForExtensions(true); }",
        ]),

        ("java/empty-database-password",
        [
            """Object f(String u) throws Exception { return DriverManager.getConnection(u, "a", ""); }""",
        ]),

        ("java/session-id-from-request",
        [
            "String f(HttpServletRequest q) { return q.getRequestedSessionId(); }",
        ]),

        ("java/custom-crypto",
        [
            "class A extends MessageDigest { }",
        ]),

        ("java/route-without-method",
        [
            """@RequestMapping("/a") void f() { }""",
        ]),

        ("java/command-from-path",
        [
            """Object f() { return new ProcessBuilder("git", "status"); }""",
        ]),

        ("java/regex-dos",
        [
            """boolean f(String a) { return a.matches("(b+)+c"); }""",
        ]),

        ("java/hardcoded-ip",
        [
            """String a = "10.1.2.3";""",
        ]),

        ("java/log-injection",
        [
            """void f(HttpServletRequest q) { log.info("a {}", q.getParameter("a")); }""",
        ]),

        ("java/case-insensitive-unicode-regex",
        [
            """Pattern a = Pattern.compile("é", Pattern.CASE_INSENSITIVE);""",
        ]),

        ("java/possessive-quantifier-fails",
        [
            """Pattern a = Pattern.compile("b\\d++\\d");""",
        ]),

        ("java/regex-boundary-never-matches",
        [
            """Pattern a = Pattern.compile("$b");""",
        ]),

        ("java/regex-group-missing",
        [
            """Pattern a = Pattern.compile("(b)\\2");""",
        ]),

        ("java/regex-named-group-missing",
        [
            """private static final Pattern P = Pattern.compile("(?<year>\\d+)"); String f(String a) { Matcher m = P.matcher(a); return m.group("month"); }""",
        ]),

        ("java/replacement-group-missing",
        [
            """String f(String a) { return a.replaceAll("(b)", "$2"); }""",
        ]),

        ("java/regex-in-loop",
        [
            """boolean f(String a) { return Pattern.compile("b+").matcher(a).matches(); }""",
        ]),

        ("java/replace-all-without-regex",
        [
            """String f(String a) { return a.replaceAll("b", "c"); }""",
        ]),

        ("java/lazy-dot-before-delimiter",
        [
            """Pattern a = Pattern.compile("<.+?>");""",
        ]),

        ("java/test-without-assertion",
        [
            "@Test void f() { g(); }",
        ]),

        ("java/ignored-test",
        [
            "@Test @Disabled void f() { }",
        ]),

        ("java/test-class-without-tests",
        [
            "class OrderTest { void f() { } }",
        ]),

        ("java/sleep-in-test",
        [
            "@Test void f() throws Exception { Thread.sleep(100); }",
        ]),

        ("java/constant-assertion",
        [
            "@Test void f() { assertTrue(true); }",
            "@Test void f() { assertEquals(null, a); }",
        ]),

        ("java/incomplete-assertion",
        [
            "@Test void f() { assertThat(a); }",
        ]),

        ("java/swapped-assertion-arguments",
        [
            "@Test void f() { assertEquals(g(), 1); }",
        ]),

        ("java/assertion-of-itself",
        [
            "@Test void f() { assertEquals(a, a); }",
        ]),

        ("java/several-calls-in-assert-throws",
        [
            "@Test void f() { assertThrows(IOException.class, () -> { a.b(); a.c(); }); }",
        ]),

        ("java/assert-throws-by-hand",
        [
            "@Test void f() { try { a.b(); fail(); } catch (IOException e) { } }",
            "@Test(expected = IOException.class) void f() { a.b(); }",
        ]),

        ("java/assertion-swallowed-by-catch",
        [
            "@Test void f() { try { assertEquals(1, g()); } catch (Throwable e) { h(); } }",
        ]),

        ("java/nested-test-class",
        [
            "class A { class B { @Test void f() { } } }",
        ]),

        ("java/test-not-run",
        [
            "@Test private void f() { g(); }",
        ]),

        ("java/assertj-description-too-late",
        [
            """@Test void f() { assertThat(a).isTrue().as("b"); }""",
        ]),

        ("java/assertion-in-production",
        [
            "import static org.junit.Assert.assertTrue; @Service class A { }",
        ]),

        ("java/competing-test-annotations",
        [
            "@Test @ParameterizedTest void f(int a) { }",
        ]),

        ("java/mocks-not-initialized",
        [
            "class A { @Mock B b; @Test void f() { b.c(); } }",
        ]),

        ("java/mixed-argument-matchers",
        [
            "@Test void f() { verify(a).b(any(), 1); }",
        ]),

        ("java/superfluous-eq-matcher",
        [
            "@Test void f() { verify(a).b(eq(1), eq(2)); }",
        ]),

        ("java/lifecycle-method-twice",
        [
            "class A { @BeforeEach void f() { } @BeforeEach void g() { } }",
        ]),

        ("java/assert-in-test",
        [
            "@Test void f() { assert a == 1; }",
        ]),

        ("java/mixed-junit-versions",
        [
            "import org.junit.Before; import org.junit.jupiter.api.Test; class A { @Before public void f() { } @Test void g() { } }",
        ]),

        ("java/random-test-data",
        [
            "@Test void f() { int a = new Random().nextInt(3); }",
        ]),

        ("java/current-time-in-test",
        [
            "@Test void f() { LocalDate a = LocalDate.now(); }",
        ]),

        ("java/too-many-assertions",
        [
            "@Test void f() { a(1); assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a);assertTrue(a); }",
        ]),

        ("java/public-junit5-test",
        [
            "@Test public void f() { g(); }",
        ]),

        ("java/roundabout-assertion",
        [
            "@Test void f() { assertTrue(a.equals(b)); }",
            "@Test void f() { assertThat(a.size()).isEqualTo(3); }",
        ]),

        ("java/test-without-annotation",
        [
            "class A { @Test public void testB() { } public void testC() { } }",
        ]),

        ("java/invalid-regex",
        [
            """Pattern a = Pattern.compile("(b");""",
        ]),

        ("java/regex-matches-nothing-repeated",
        [
            """Pattern a = Pattern.compile("(?:b*c?)*");""",
        ]),

        ("java/complex-regex",
        [
            """Pattern a = Pattern.compile("(?:(?:(?:a|b)+|(?:c|d)*)+|(?:(?:e|f)?|[g-i]+)*)+x*y*z*");""",
        ]),

        ("java/mixed-regex-anchors",
        [
            """Pattern a = Pattern.compile("^b|c|d$");""",
        ]),

        ("java/combined-character-in-class",
        [
            """Pattern a = Pattern.compile("[👍🏽]");""",
        ]),

        ("java/duplicate-in-regex-class",
        [
            """Pattern a = Pattern.compile("[a-zb]");""",
        ]),

        ("java/useless-lazy-quantifier",
        [
            """Pattern a = Pattern.compile("b.*?");""",
        ]),

        ("java/regex-single-character-alternatives",
        [
            """Pattern a = Pattern.compile("(?:b|c|d)");""",
        ]),

        ("java/empty-regex-alternative",
        [
            """Pattern a = Pattern.compile("(?:b||c)");""",
        ]),

        ("java/repeated-spaces-in-regex",
        [
            """Pattern a = Pattern.compile("b   c");""",
        ]),

        ("java/empty-regex-group",
        [
            """Pattern a = Pattern.compile("b()");""",
        ]),

        ("java/verbose-regex",
        [
            """Pattern a = Pattern.compile("[0-9]{1,}");""",
        ]),

        ("java/regex-single-character-class",
        [
            """Pattern a = Pattern.compile("[b]c");""",
        ]),

        ("java/method-naming",
        [
            "void Do_it() { }",
        ]),

        ("java/type-naming",
        [
            "class my_class { }",
        ]),

        ("java/constant-naming",
        [
            "private static final int maxSize = 3;",
        ]),

        ("java/variable-naming",
        [
            "void f() { int My_count = 1; }",
        ]),

        ("java/package-naming",
        [
            "package a.myPackage; class A { }",
        ]),

        ("java/member-names-alike",
        [
            "class A { void setUp() { } void setup() { } }",
        ]),

        ("java/method-named-like-class",
        [
            "class A { void A() { } }",
        ]),

        ("java/restricted-name",
        [
            "void f() { int permits = 1; }",
        ]),

        ("java/misleading-exception-name",
        [
            "class OrderException { }",
        ]),

        ("java/name-of-parent",
        [
            "class Date extends java.util.Date { }",
        ]),

        ("java/boolean-method-naming",
        [
            "boolean getOpen() { return a; }",
        ]),

        ("java/file-too-long",
        [
            "class A { " + string.Concat(Enumerable.Repeat("\n", 1100)) + " }",
        ]),

        ("java/method-too-long",
        [
            "class A { void f() { " + string.Concat(Enumerable.Repeat("\n", 1100)) + " } }",
        ]),

        ("java/lambda-too-long",
        [
            "class A { void f() { g(() -> { " + string.Concat(Enumerable.Repeat("\n", 1100)) + " }); } }",
        ]),

        ("java/too-many-parameters",
        [
            "void f(int a, int b, int c, int d, int e, int g, int h, int i) { }",
        ]),

        ("java/too-many-members",
        [
            "class A { int a1; int a2; int a3; int a4; int a5; int a6; int a7; int a8; int a9; int b1; int b2; int b3; int b4; int b5; int b6; int b7; int b8; int b9; int c1; int c2; int c3; int c4; int c5; int c6; int c7; int c8; int c9; int d1; int d2; int d3; int d4; int d5; int d6; int d7; int d8; int d9; }",
        ]),

        ("java/complex-condition",
        [
            "boolean f() { return a && b && c && d && e; }",
        ]),

        ("java/deep-nesting",
        [
            "{ if (a) { for (;;) { while (b) { if (c) { d(); } } } } }",
        ]),

        ("java/cognitive-complexity",
        [
            "{ if (a) { if (b) { if (c) { if (d) { if (e) { if (f) { g(); } } } } } } }",
        ]),

        ("java/cyclomatic-complexity",
        [
            "boolean f() { return a && b && c && d && e && g && h && i && j && k && l; }",
        ]),

        ("java/too-many-returns",
        [
            "int f() { if (a) { return 1; } if (b) { return 2; } if (c) { return 3; } return 4; }",
        ]),

        ("java/too-many-switch-cases",
        [
            "{ switch (a) { " + string.Concat(Enumerable.Range(1, 40).Select(i => $"case {i}: break; ")) + " } }",
        ]),

        ("java/long-switch-case",
        [
            "class A { void f() { switch (a) { case 1: b(); " + string.Concat(Enumerable.Repeat("\n", 1100)) + " c(); } } }",
        ]),

        ("java/duplicate-string-literal",
        [
            """{ f("hello"); f("hello"); f("hello"); f("hello"); }""",
        ]),

        ("java/deep-inheritance",
        [
            "class A { static class B { } static class C extends B { } static class D extends C { } static class E extends D { } static class F extends E { } static class G extends F { } static class H extends G { } }",
        ]),

        ("java/console-output",
        [
            """{ System.out.println("a"); }""",
        ]),

        ("java/unused-label",
        [
            "{ a: for (;;) { b(); } }",
        ]),

        ("java/label",
        [
            "{ a: for (;;) { for (;;) { break a; } } }",
        ]),

        ("java/collapsible-if",
        [
            "{ if (a) { if (b) { c(); } } }",
        ]),

        ("java/unused-private-member",
        [
            "private int a;",
            "private void f() { f(); }",
        ]),

        ("java/unused-local",
        [
            "{ int a = 1; }",
        ]),

        ("java/unused-parameter",
        [
            "private void f(int a) { g(); }",
        ]),

        ("java/unused-type-parameter",
        [
            "<T> void f() { }",
        ]),

        ("java/unused-import",
        [
            "import java.util.List; class A { }",
        ]),

        ("java/unused-throws",
        [
            "void f() throws IOException, Exception { g(); }",
        ]),

        ("java/redundant-parentheses",
        [
            "int f() { return ((a + b)); }",
        ]),

        ("java/finalize-overridden",
        [
            "protected void finalize() { a.close(); }",
        ]),

        ("java/empty-statement",
        [
            "{ a();; }",
        ]),

        ("java/shadowed-field",
        [
            "class A { private int b; void f() { int b = 1; g(b); } }",
        ]),

        ("java/utility-class-constructor",
        [
            "class A { static int a() { return 1; } static int b() { return 2; } }",
        ]),

        ("java/general-exception-thrown",
        [
            """{ throw new RuntimeException("a"); }""",
        ]),

        ("java/assignment-in-expression",
        [
            "{ if ((a = b()) > 1) { c(); } }",
        ]),

        ("java/deprecated-without-explanation",
        [
            "@Deprecated void f() { }",
        ]),

        ("java/modifier-order",
        [
            "static public void f() { }",
        ]),

        ("java/redundant-boolean-literal",
        [
            "boolean f(boolean a) { return a == true; }",
            "boolean f(int a) { return a > 1 ? true : false; }",
        ]),

        ("java/if-returning-booleans",
        [
            "boolean f() { if (a > 1) { return true; } else { return false; } }",
        ]),

        ("java/literal-on-the-right",
        [
            """boolean f(String a) { return a.equals("b"); }""",
        ]),

        ("java/todo-comment",
        [
            "void f() { /* TODO: more */ }",
        ]),

        ("java/nested-try",
        [
            "{ try { try { a(); } catch (IOException e) { b(); } } catch (Exception e) { c(); } }",
        ]),

        ("java/exit-call",
        [
            "void f() { System.exit(1); }",
        ]),

        ("java/old-collection",
        [
            "{ Object a = new Vector<String>(); }",
        ]),

        ("java/count-instead-of-empty",
        [
            "boolean f(List<String> a) { return a.size() == 0; }",
        ]),

        ("java/case-changed-for-comparison",
        [
            "boolean f(String a, String b) { return a.toLowerCase().equals(b.toLowerCase()); }",
        ]),

        ("java/boxed-only-for-tostring",
        [
            """String f(int a) { return "" + a; }""",
        ]),

        ("java/missing-override",
        [
            """public String toString() { return "a"; }""",
        ]),

        ("java/mutable-exception-field",
        [
            "class AException extends Exception { private int code; }",
        ]),

        ("java/swallowed-exception",
        [
            """{ try { a(); } catch (IOException e) { throw new IllegalStateException("b"); } }""",
        ]),

        ("java/null-collection-returned",
        [
            "List<String> f() { return null; }",
        ]),

        ("java/instance-initializer",
        [
            "class A { int b; { b = 1; } }",
        ]),

        ("java/error-caught",
        [
            "{ try { a(); } catch (NullPointerException e) { b(); } }",
        ]),

        ("java/clone-without-cloneable",
        [
            "class A { public Object clone() { return new A(); } }",
        ]),

        ("java/useless-override",
        [
            "@Override protected void f(int a) { super.f(a); }",
        ]),

        ("java/empty-method",
        [
            "class A { void f() { } }",
            "{ if (a) { } }",
        ]),

        ("java/sun-package",
        [
            "import sun.misc.Unsafe; class A { }",
        ]),

        ("java/exception-type-test",
        [
            "{ try { a(); } catch (Exception e) { if (e instanceof IOException) { b(); } } }",
        ]),

        ("java/error-extended",
        [
            "class A extends Error { }",
        ]),

        ("java/array-brackets-on-name",
        [
            "private int a[];",
        ]),

        ("java/nested-block",
        [
            "{ { int a = 1; b(a); } }",
        ]),

        ("java/high-coupling",
        [
            "class A { A1 a1; A2 a2; A3 a3; A4 a4; A5 a5; A6 a6; A7 a7; A8 a8; A9 a9; B1 b1; B2 b2; B3 b3; B4 b4; B5 b5; B6 b6; B7 b7; B8 b8; B9 b9; C1 c1; C2 c2; C3 c3; C4 c4; C5 c5; C6 c6; C7 c7; C8 c8; C9 c9; D1 d1; D2 d2; D3 d3; D4 d4; }",
        ]),

        ("java/missing-braces",
        [
            "{ if (a) b(); }",
        ]),

        ("java/comparable-without-equals",
        [
            "class A implements Comparable<A> { public int compareTo(A o) { return 0; } }",
        ]),

        ("java/constant-interface",
        [
            "interface A { int B = 1; }",
        ]),

        ("java/gc-collect",
        [
            "{ System.gc(); }",
        ]),

        ("java/label-in-switch",
        [
            "{ switch (a) { case 1: b(); foo: c(); break; } }",
        ]),

        ("java/commented-out-code",
        [
            "class A { void f() { \n// int a = b();\n c(); } }",
        ]),

        ("java/else-if-without-else",
        [
            "{ if (a) { b(); } else if (c) { d(); } }",
        ]),

        ("java/for-as-while",
        [
            "{ for (; a;) { b(); } }",
        ]),

        ("java/loop-counter-changed",
        [
            "{ for (int i = 0; i < 3; i++) { if (a) { i++; } } }",
        ]),

        ("java/loop-updates-other-variable",
        [
            "{ for (int i = 0; i < 10; j++) { b(); } }",
        ]),

        ("java/switch-fall-through",
        [
            "{ switch (a) { case 1: b(); case 2: c(); break; } }",
        ]),

        ("java/small-switch",
        [
            "{ switch (a) { case 1: b(); break; default: c(); } }",
        ]),

        ("java/suppressed-warning",
        [
            """@SuppressWarnings("unchecked") void f() { }""",
        ]),

        ("java/switch-without-default",
        [
            "{ switch (a) { case 1: b(); break; } }",
        ]),

        ("java/logger-declaration",
        [
            "import org.slf4j.Logger; class A { Logger log; }",
        ]),

        ("java/several-loggers",
        [
            "import org.slf4j.Logger; class A { static Logger a = LoggerFactory.getLogger(A.class); static Logger b = LoggerFactory.getLogger(A.class); }",
        ]),

        ("java/logger-of-another-class",
        [
            "class A { static Object a = LoggerFactory.getLogger(B.class); }",
        ]),

        ("java/octal-literal",
        [
            "int a = 010;",
        ]),

        ("java/concrete-collection-type",
        [
            "public ArrayList<String> f() { return a; }",
        ]),

        ("java/several-loop-exits",
        [
            "{ for (;;) { if (a) { break; } if (b) { continue; } c(); } }",
        ]),

        ("java/mutable-public-field",
        [
            "class A { public int b; void f() { } }",
        ]),

        ("java/locale-dependent-case",
        [
            "String f(String a) { return a.toLowerCase(); }",
        ]),

        ("java/wildcard-return-type",
        [
            "public List<? extends A> f() { return a; }",
        ]),

        ("java/value-returned-at-once",
        [
            "int f() { int a = b(); return a; }",
        ]),

        ("java/raw-empty-collection",
        [
            "Object f() { return Collections.EMPTY_LIST; }",
        ]),

        ("java/block-lambda",
        [
            "{ f(x -> { return x + 1; }); }",
        ]),

        ("java/anonymous-class-as-lambda",
        [
            "Object f() { return new Runnable() { public void run() { g(); } }; }",
        ]),

        ("java/parenthesized-lambda-parameter",
        [
            "{ f((x) -> x + 1); }",
        ]),

        ("java/lambda-as-method-reference",
        [
            "{ f(x -> this.g(x)); }",
        ]),

        ("java/enum-map",
        [
            "class A { enum B { C } Map<B, String> d = new HashMap<>(); }",
        ]),

        ("java/string-concatenation-in-loop",
        [
            """String f(List<String> a) { String b = ""; for (String c : a) { b += c; } return b; }""",
        ]),

        ("java/several-declarations",
        [
            "{ int a, b; }",
        ]),

        ("java/npe-thrown",
        [
            """{ throw new NullPointerException("a"); }""",
        ]),

        ("java/virtual-call-in-constructor",
        [
            "class A { A() { b(); } void b() { } }",
        ]),

        ("java/nested-switch",
        [
            "{ switch (a) { case 1: switch (b) { case 2: c(); } } }",
        ]),

        ("java/wait-on-condition",
        [
            "void f(Condition a) throws Exception { a.wait(); }",
        ]),

        ("java/overwritten-assignment",
        [
            "void f() { int a = b(); a = c(); d(a); }",
        ]),

        ("java/redundant-tostring",
        [
            "String f(String a) { return a.toString(); }",
        ]),

        ("java/duplicate-branch",
        [
            "{ if (a) { b(); c(); } else if (d) { b(); c(); } else { e(); } }",
        ]),

        ("java/redundant-cast",
        [
            "Object f(String a) { return (String) a; }",
        ]),

        ("java/redundant-supertype",
        [
            "class A extends Object { }",
        ]),

        ("java/inverted-boolean-check",
        [
            "boolean f() { return !(a == b); }",
        ]),

        ("java/default-encoding",
        [
            "byte[] f(String a) { return a.getBytes(); }",
        ]),

        ("java/not-serializable-field",
        [
            "class A implements Serializable { private B b; static class B { } }",
        ]),

        ("java/several-types-in-file",
        [
            "class A { } class B { }",
        ]),

        ("java/missing-serial-version",
        [
            "class A implements Serializable { }",
        ]),

        ("java/inner-serializable-class",
        [
            "class A { class B implements Serializable { } }",
        ]),

        ("java/undisposed-local",
        [
            "void f(File a) throws IOException { FileInputStream b = new FileInputStream(a); b.read(); }",
        ]),

        ("java/empty-class",
        [
            "class A { }",
        ]),

        ("java/url-in-hash",
        [
            "private Set<URL> a;",
        ]),

        ("java/needless-constructor",
        [
            """Object f() { return new String("a"); }""",
            "Object f() { return new Integer(1); }",
        ]),

        ("java/object-only-for-class",
        [
            "Object f() { return new A().getClass(); }",
        ]),

        ("java/log-and-rethrow",
        [
            """{ try { a(); } catch (IOException e) { log.error("b", e); throw e; } }""",
        ]),

        ("java/random-double-as-int",
        [
            "int f(Random a) { return (int) (a.nextDouble() * 10); }",
        ]),

        ("java/old-date-class",
        [
            "Object f() { return new Date(); }",
        ]),

        ("java/identical-catches",
        [
            "{ try { a(); } catch (IOException e) { b(e); } catch (SQLException e) { b(e); } }",
        ]),

        ("java/long-number-without-underscores",
        [
            "int a = 1000000;",
        ]),

        ("java/protected-in-final",
        [
            "final class A { protected int b; }",
        ]),

        ("java/equals-not-overridden",
        [
            "class A { static class B { public boolean equals(Object o) { return true; } } static class C extends B { private int d; } }",
        ]),

        ("java/non-short-circuit",
        [
            "boolean f(String a) { return a != null & a.isEmpty(); }",
        ]),

        ("java/pointless-math",
        [
            "double f(int a) { return Math.floor(a); }",
        ]),

        ("java/switch-instead-of-if-chain",
        [
            "{ if (a == 1) { b(); } else if (a == 2) { c(); } else if (a == 3) { d(); } else if (a == 4) { e(); } }",
        ]),

        ("java/modulus-equality",
        [
            "boolean f(int a) { return a % 2 == 1; }",
        ]),

        ("java/collect-with-add",
        [
            "void f(List<String> a, List<String> b) { a.stream().map(c -> c).forEach(b::add); }",
        ]),

        ("java/wildcard-import",
        [
            "import java.util.*; class A { List<String> b; }",
        ]),

        ("java/static-through-object",
        [
            "void f(Thread t) throws Exception { t.sleep(10); }",
        ]),

        ("java/catch-all",
        [
            "{ try { a(); } catch (Exception e) { b(e); } }",
        ]),

        ("java/swapped-arguments",
        [
            "void resize(int width, int height) { } void f(int width, int height) { resize(height, width); }",
        ]),

        ("java/linear-collection-call",
        [
            "void f(List<String> a, List<String> b) { for (String c : a) { if (b.contains(c)) { d(); } } }",
        ]),

        ("java/wait-without-loop",
        [
            "synchronized void f() throws Exception { if (!a) { wait(); } }",
        ]),

        ("java/missing-diamond",
        [
            "private List<String> a = new ArrayList<String>();",
        ]),

        ("java/boolean-parameter",
        [
            "public void f(boolean a) { if (a) { b(); } else { c(); } }",
        ]),

        ("java/delete-on-exit",
        [
            "void f(File a) { a.deleteOnExit(); }",
        ]),

        ("java/could-be-static",
        [
            "class A { private int f(int a) { return a + 1; } }",
        ]),

        ("java/redundant-modifier",
        [
            "interface A { public void b(); }",
            "class A { static enum B { C } }",
        ]),

        ("java/exposed-array",
        [
            "private int[] a; public int[] getA() { return a; }",
        ]),

        ("java/shadowed-parent-field",
        [
            "class A { static class B { int c; } static class D extends B { int c; } }",
        ]),

        ("java/thread-as-runnable",
        [
            "void f(ExecutorService e) { e.submit(new Thread(r)); }",
        ]),

        ("java/utility-class-created",
        [
            "class A { Object f() { return new B(); } static class B { static void c() { } } }",
        ]),

        ("java/synchronized-on-lock",
        [
            "private final Lock a = new ReentrantLock(); void f() { synchronized (a) { b(); } }",
        ]),

        ("java/unsafe-lazy-field",
        [
            "private static A a; static A f() { if (a == null) { a = new A(); } return a; }",
        ]),

        ("java/null-boolean",
        [
            "Boolean f() { return null; }",
        ]),

        ("java/log-template-not-constant",
        [
            """void f(String a) { log.debug("b " + a); }""",
        ]),

        ("java/synchronized-read-object",
        [
            "private synchronized void readObject(ObjectInputStream a) { }",
        ]),

        ("java/misleading-indentation",
        [
            "class A { void f() { \n  if (a)\n    b();\n    c();\n } }",
        ]),

        ("java/index-of-positive",
        [
            """boolean f(String a) { return a.indexOf("b") > 0; }""",
        ]),

        ("java/thread-started-in-constructor",
        [
            "class A { A() { new Thread(b).start(); } }",
        ]),

        ("java/inner-class-could-be-static",
        [
            "class A { int b; class C { int d; } }",
        ]),

        ("java/static-written-by-instance",
        [
            "private static int a; void f() { a++; }",
        ]),

        ("java/assertion-without-message",
        [
            "@Test void f() { assertTrue(a); }",
        ]),

        ("java/useless-catch",
        [
            "{ try { a(); } catch (IOException e) { throw e; } }",
        ]),

        ("java/key-set-lookup",
        [
            "void f(Map<String, String> a) { for (String b : a.keySet()) { c(b, a.get(b)); } }",
        ]),

        ("java/unicode-escape",
        [
            """String a = "caf\u00e9";""",
        ]),

        ("java/reflection-of-private-members",
        [
            "void f(Field a) { a.setAccessible(true); }",
        ]),

        ("java/array-copied-by-loop",
        [
            "void f(int[] a, int[] b) { for (int i = 0; i < a.length; i++) { b[i] = a[i]; } }",
            "void f(List<String> a, List<String> b) { for (String c : a) { b.add(c); } }",
        ]),

        ("java/thread-group",
        [
            """Object f() { return new ThreadGroup("a"); }""",
        ]),

        ("java/concatenation-in-append",
        [
            """void f(StringBuilder a, String b) { a.append("c" + b); }""",
        ]),

        ("java/default-field-initializer",
        [
            "private int a = 0;",
        ]),

        ("java/unused-stringbuilder",
        [
            "void f(String a) { StringBuilder b = new StringBuilder(); b.append(a); }",
        ]),

        ("java/mutable-enum",
        [
            "enum A { B; public int c; }",
        ]),

        ("java/nested-ternary",
        [
            "int f() { return a ? 1 : b ? 2 : 3; }",
        ]),

        ("java/this-escapes-constructor",
        [
            "class A { A(B b) { b.add(this); } }",
        ]),

        ("java/constant-method",
        [
            "private int f() { return 3; }",
        ]),

        ("java/optional-parameter",
        [
            "void f(Optional<String> a) { }",
        ]),

        ("java/redundant-jump",
        [
            "void f() { a(); return; }",
        ]),

        ("java/boxed-array-stream",
        [
            "Object f(String[] a) { return Arrays.asList(a).stream(); }",
        ]),

        ("java/stream-for-each",
        [
            "void f(List<String> a) { a.stream().forEach(b -> c(b)); }",
        ]),

        ("java/raw-type",
        [
            "private List a;",
        ]),

        ("java/stream-peek",
        [
            "void f(List<String> a) { a.stream().peek(b -> c(b)).count(); }",
        ]),

        ("java/redundant-varargs-array",
        [
            """Object f() { return Arrays.asList(new String[] { "a", "b" }); }""",
        ]),

        ("java/joined-conditionals",
        [
            "class A { void f() { if (a) {\n b();\n } if (c) {\n d();\n } } }",
        ]),

        ("java/roundabout-stream",
        [
            "boolean f(List<String> a) { return a.stream().filter(b -> c(b)).findFirst().isPresent(); }",
            "boolean f(List<String> a) { return a.stream().filter(b -> c(b)).count() > 0; }",
        ]),

        ("java/file-delete",
        [
            "void f(File a) { a.delete(); }",
        ]),

        ("java/thread-local-initial-value",
        [
            """private static final Object A = new ThreadLocal<String>() { protected String initialValue() { return "a"; } };""",
        ]),

        ("java/redundant-close",
        [
            "void f() throws Exception { try (InputStream a = b()) { c(a); a.close(); } }",
        ]),

        ("java/identical-methods",
        [
            "class A { void f() {\n a();\n b();\n c();\n } void g() {\n a();\n b();\n c();\n } }",
        ]),

        ("java/null-check-with-instanceof",
        [
            "boolean f(Object a) { return a != null && a instanceof String; }",
        ]),

        ("java/assert-on-argument",
        [
            "public void f(String a) { assert a != null; b(a); }",
        ]),

        ("java/hex-without-padding",
        [
            "void f(StringBuilder a, byte b) { a.append(Integer.toHexString(b & 0xff)); }",
        ]),

        ("java/request-mapping-variant",
        [
            """@RequestMapping(value = "/a", method = RequestMethod.GET) void f() { }""",
        ]),

        ("java/default-case-in-the-middle",
        [
            "{ switch (a) { case 1: b(); break; default: c(); break; case 2: d(); } }",
        ]),

        ("java/enum-equals",
        [
            "class A { enum B { C } boolean f(B a) { return B.C.equals(a); } }",
        ]),

        ("java/substring-before-search",
        [
            """boolean f(String a) { return a.substring(3).startsWith("b"); }""",
        ]),

        ("java/nullable-primitive",
        [
            "@Nullable int f() { return 1; }",
        ]),

        ("java/guava-instead-of-java",
        [
            "import com.google.common.base.Optional; class A { Optional<String> b; }",
        ]),

        ("java/jdbc-driver-loading",
        [
            """{ Class.forName("org.postgresql.Driver"); }""",
        ]),

        ("java/final-type-bound",
        [
            "private List<? extends String> a;",
        ]),

        ("java/type-parameter-shadowed",
        [
            "class A<T> { <T> void f(T a) { } }",
        ]),

        ("java/remove-in-loop",
        [
            "void f(List<String> a) { for (int i = 0; i < a.size(); i++) { if (b(i)) { a.remove(i); } } }",
        ]),

        ("java/public-abstract-constructor",
        [
            "abstract class A { public A() { } }",
        ]),

        ("java/pattern-matching-instanceof",
        [
            "void f(Object a) { if (a instanceof String) { String b = (String) a; c(b); } }",
        ]),

        ("java/class-is-instance",
        [
            "boolean f(Object a) { return String.class.isInstance(a); }",
        ]),

        ("java/stream-to-list",
        [
            "Object f(List<String> a) { return a.stream().collect(Collectors.toUnmodifiableList()); }",
        ]),

        ("java/redundant-record-member",
        [
            "record A(int b) { public int b() { return b; } }",
        ]),

        ("java/record-getter",
        [
            "record A(int b) { int getB() { return b + 1; } }",
        ]),

        ("java/field-injection",
        [
            "@Autowired private A a;",
        ]),

        ("java/proxied-self-call",
        [
            "class A { void f() { g(); } @Transactional public void g() { } }",
        ]),

        ("java/optional-primitive-parameter",
        [
            "void f(@RequestParam(required = false) int a) { }",
        ]),

        ("java/redundant-response-body",
        [
            """@RestController class A { @ResponseBody @GetMapping("/a") String f() { return "a"; } }""",
        ]),

        ("java/rest-controller",
        [
            "@Controller @ResponseBody class A { }",
        ]),

        ("java/redundant-autowired",
        [
            "class A { @Autowired A(B b) { } }",
        ]),

        ("java/generic-component",
        [
            "@Component class OrderService { }",
        ]),

        ("java/injected-static-field",
        [
            "@Autowired private static A a;",
        ]),

        ("java/cacheable-and-cache-put",
        [
            """@Cacheable("a") @CachePut("a") public A f() { return b; }""",
        ]),

        ("java/cache-on-interface",
        [
            """interface A { @Cacheable("a") B f(); }""",
        ]),

        ("java/init-binder-result",
        [
            """@InitBinder String f(WebDataBinder a) { return "b"; }""",
        ]),

        ("java/page-without-pageable",
        [
            "import org.springframework.data.domain.Page; interface A extends JpaRepository<B, Long> { Page<B> findByC(String c); }",
        ]),

        ("java/eager-fetch",
        [
            "@OneToMany(fetch = FetchType.EAGER) private List<A> a;",
        ]),

        ("java/one-to-many-without-owner",
        [
            "@OneToMany private List<A> a;",
        ]),

        ("java/select-all",
        [
            """String a = "SELECT * FROM b";""",
        ]),

        ("java/prepared-statement-in-loop",
        [
            """void f(Connection a) throws Exception { for (int i = 0; i < 3; i++) { a.prepareStatement("SELECT b FROM c").execute(); } }""",
        ]),

        ("java/lowercase-long-suffix",
        [
            "long a = 10l;",
        ]),

        ("java/increment-in-expression",
        [
            "void f() { a(b[i++]); }",
        ]),

        ("java/loop-ends-on-equality",
        [
            "{ for (int i = 0; i != 10; i += 3) { a(); } }",
        ]),

        ("java/hand-written-constant",
        [
            "double f(double a) { return a * 3.14159; }",
        ]),

        ("java/same-call-in-both-branches",
        [
            "int f() { return a ? g(1) : g(2); }",
        ]),

        ("java/float-from-double",
        [
            "float f() { return (float) 1.5; }",
        ]),

        ("java/null-safe-equals",
        [
            "boolean f() { return a == null ? b == null : a.equals(b); }",
        ]),

        ("java/collections-sort",
        [
            "void f(List<String> a) { Collections.sort(a); }",
        ]),

        ("java/format-without-values",
        [
            """String f() { return String.format("a"); }""",
        ]),

        ("java/optional-of-collection",
        [
            "Optional<List<String>> f() { return a; }",
        ]),

        ("java/negated-ternary",
        [
            "int f() { return !a ? 1 : 2; }",
        ]),

        ("java/field-could-be-final",
        [
            "class A { private int b; A(int b) { this.b = b; } int c() { return b; } }",
        ]),

        ("java/array-shorthand",
        [
            "int[] a = new int[] { 1 };",
        ]),

        ("java/redundant-qualified-this",
        [
            "class A { int b; int c() { return A.this.b; } }",
        ]),

        ("java/list-replaced-by-index",
        [
            "void f(List<String> a) { for (int i = 0; i < a.size(); i++) { a.set(i, a.get(i).trim()); } }",
        ]),

        ("java/manual-clamp",
        [
            "int f(int a) { return Math.max(0, Math.min(10, a)); }",
        ]),

        ("java/main-not-started",
        [
            "public static int main(String[] a) { return 1; }",
        ]),

        ("java/ignored-pool-maximum",
        [
            "void f(ScheduledThreadPoolExecutor a) { a.setMaximumPoolSize(3); }",
        ]),

        ("java/float-counter",
        [
            "void f(double a) { a++; }",
        ]),

        ("java/regex-as-text",
        [
            """class C { String[] f(String a) { return a.split("."); } }""",
        ]),

        ("java/wait-with-two-locks",
        [
            "class C { void f() throws Exception { synchronized (a) { synchronized (b) { while (c) { b.wait(); } } } } }",
        ]),

        ("java/assertion-on-empty",
        [
            "class C { @Test void f() { List<String> a = g(); assertThat(a).allMatch(b -> b.isBlank()); } }",
        ]),

        ("java/consumer-without-assertion",
        [
            "class C { @Test void f() { assertThat(a).satisfies(b -> b.isOpen()); } }",
        ]),

        ("java/value-type-identity",
        [
            "import java.time.LocalDate; class C { boolean f(LocalDate a, LocalDate b) { return a == b; } }",
        ]),

        ("java/float-order-by-subtraction",
        [
            "class C { double a; public int compareTo(C o) { double b = o.a; return (int) (b - 1.5); } }",
        ]),

        ("java/equals-mixes-fields",
        [
            "class C { int a; int b; public boolean equals(Object o) { C c = (C) o; return a == c.a && b == c.a; } }",
        ]),

        ("java/hash-of-uncompared-field",
        [
            "class C { int a; int b; public boolean equals(Object o) { C c = (C) o; return a == c.a; } public int hashCode() { return a + b; } }",
        ]),

        ("java/duplicate-data-provider",
        [
            """class C { @DataProvider(name = "a") Object[][] f() { return x; } @DataProvider(name = "a") Object[][] g() { return y; } }""",
        ]),

        ("java/duration-get-unit",
        [
            "import java.time.Duration; import java.time.temporal.ChronoUnit; class C { long f(Duration a) { return a.get(ChronoUnit.MINUTES); } }",
        ]),

        ("java/not-a-comparator",
        [
            "class C { void f(Stream<Integer> a) { a.sorted(Math::max); } }",
        ]),

        ("java/constant-instance-field",
        [
            "class C { private final int max = 3; }",
        ]),

        ("java/enumeration-implemented",
        [
            "import java.util.Enumeration; class C implements Enumeration<String> { }",
        ]),

        ("java/missing-javadoc",
        [
            "public class C { }",
        ]),

        ("java/member-order",
        [
            "class C { void f() { } int a; }",
        ]),

        ("java/default-package",
        [
            "public class C { }",
        ]),

        ("java/field-as-local",
        [
            "class C { private int a; int f() { a = 3; return a + 1; } }",
        ]),

        ("java/abstract-class-as-interface",
        [
            "abstract class C { public abstract void f(); }",
        ]),

        ("java/field-named-like-class",
        [
            "class Address { String address; }",
        ]),

        ("java/package-private-field",
        [
            "class C { int a; }",
        ]),

        ("java/useless-transient",
        [
            "class C { private transient int a; }",
        ]),

        ("java/result-set-is-last",
        [
            "import java.sql.ResultSet; class C { void f(ResultSet a) throws Exception { if (a.isLast()) { b(); } } }",
        ]),

        ("java/control-character-in-literal",
        [
            "class C { String a = \"b\tc\"; }",
        ]),

        ("java/long-inner-class",
        [
            "class C { class D {" + string.Concat(Enumerable.Repeat("\n", 1100)) + "} }",
        ]),

        ("java/unextendable-class-not-final",
        [
            "class C { private C() { } static C of() { return new C(); } }",
        ]),

        ("java/too-many-static-imports",
        [
            "import static a.B.c; import static a.B.d; import static a.B.e; import static a.B.f; import static a.B.g; class C { }",
        ]),

        ("java/test-class-naming",
        [
            "class Orders { @Test void f() { assertTrue(a()); } }",
        ]),

        ("java/test-method-naming",
        [
            "class CTest { @Test void Finds_it() { assertTrue(a()); } }",
        ]),

        ("java/private-request-mapping",
        [
            """class C { @GetMapping("/a") private String f() { return a; } }""",
        ]),

        ("java/boxed-functional-interface",
        [
            "class C { void f(Function<String, Boolean> a) { } }",
        ]),

        ("java/byte-by-byte-stream",
        [
            "import java.io.OutputStream; class C extends OutputStream { public void write(int b) { a.add(b); } }",
        ]),

        ("java/equals-parameter-not-null",
        [
            "class C { public boolean equals(@Nonnull Object o) { return o == this; } }",
        ]),

        ("java/constructor-takes-key",
        [
            "class C { Map<Integer, List<String>> a; void f(int b) { a.computeIfAbsent(b, ArrayList::new).add(c); } }",
        ]),

        ("java/boxed-boolean-condition",
        [
            "class C { void f(Boolean a) { if (a) { b(); } } }",
        ]),

        ("java/needless-text-block",
        [
            "class C { String a = \"\"\"\n  b\"\"\" ; }",
        ]),

        ("java/junit4-test",
        [
            "import org.junit.Test; class CTest { @Test void f() { assertTrue(a()); } }",
        ]),

        ("java/assertions-to-chain",
        [
            "class CTest { @Test void f() { assertThat(a).isNotNull(); assertThat(a).hasSize(1); } }",
        ]),

        ("java/thrown-by-alone",
        [
            "class CTest { @Test void f() { assertThatThrownBy(() -> a()); } }",
        ]),

        ("java/concatenated-lines",
        [
            """class C { String a = "b\n" + "c\n" + "d"; }""",
        ]),

        ("java/needless-switch-block",
        [
            "class C { int f(int a) { return switch (a) { case 1 -> { yield 2; } default -> 3; }; } }",
        ]),

        ("java/class-as-record",
        [
            "final class P { private final int a; P(int a) { this.a = a; } int getA() { return a; } }",
        ]),

        ("java/stacked-case-labels",
        [
            "class C { void f(int a) { switch (a) { case 1: case 2: b(); break; default: c(); } } }",
        ]),

        ("java/repeated-type",
        [
            "class C { void f() { Order a = new Order(); } }",
        ]),

        ("java/redundant-permits",
        [
            "sealed interface A permits B { } record B() implements A { }",
        ]),

        ("java/collection-sized-by-elements",
        [
            "import java.util.*; class C { void f(List<String> a) { Map<String, String> b = new HashMap<>(a.size()); } }",
        ]),

        ("java/bean-naming",
        [
            """@Component("my-bean") class C { }""",
        ]),

        ("java/dirties-context-mode",
        [
            "@DirtiesContext(methodMode = MethodMode.AFTER_METHOD) class CTest { }",
        ]),

        ("java/comment-with-extra-slashes",
        [
            "class C { void f() { /// Adds one\n a(); } }",
        ]),

        ("java/scoped-value-dropped",
        [
            "class C { void f() { ScopedValue.where(A, b); } }",
        ]),

        ("java/dangling-javadoc",
        [
            "class C { void f() { /** Adds one */ a(); } }",
        ]),

        ("java/now-without-zone",
        [
            "import java.time.LocalDate; class C { Object a = LocalDate.now(); }",
        ]),

        ("java/month-as-number",
        [
            "import java.time.LocalDate; class C { Object a = LocalDate.of(2026, 3, 4); }",
        ]),

        ("java/roundabout-now",
        [
            "import java.util.Date; class C { Object a = new Date(System.currentTimeMillis()); }",
        ]),

        ("java/mock-in-then-return",
        [
            "class CTest { void f() { when(a.b()).thenReturn(mock(B.class)); } }",
        ]),

        ("java/octal-escape-before-digit",
        [
            """class C { String a = "\128"; }""",
        ]),

        ("java/static-lock-for-instance",
        [
            "class C { private static final Object GATE = new Object(); private int a; void f() { synchronized (GATE) { a++; } } }",
        ]),

        ("java/magic-number",
        [
            "class C { int f(int a) { return a * 37; } }",
        ]),

        ("java/hardcoded-uri",
        [
            """class C { String a = "https://api.example.com/v1"; }""",
        ]),
    ];

    private static readonly (string Rule, string[] Snippets)[] SonarQubeNearMisses =
    [
        ("java/finalize-called",
        [
            "protected void finalize() throws Throwable { super.finalize(); }",
        ]),

        ("java/jump-in-finally",
        [
            "int f() { try { return g(); } finally { h(); for (int i = 0; i < 3; i++) { if (i == 1) { break; } } } }",
        ]),

        ("java/wrong-finalize-signature",
        [
            "protected void finalize() { g(); }",
        ]),

        ("java/equals-parameter-type",
        [
            "class A { public boolean equals(Object other) { return other instanceof A; } }",
        ]),

        ("java/equals-without-hashcode",
        [
            "class A { public boolean equals(Object o) { return true; } public int hashCode() { return 1; } }",
        ]),

        ("java/thread-run-called",
        [
            "{ Thread t = new Thread(r); t.start(); Runnable x = r; x.run(); }",
        ]),

        ("java/misspelled-object-method",
        [
            "public int hashCode() { return 1; } boolean equal(int a, int b) { return a == b; }",
        ]),

        ("java/parameter-overwritten",
        [
            "void f(String a) { a = a.trim(); g(a); }",
        ]),

        ("java/float-equality",
        [
            "boolean f(double a) { return a == 0.0 || a == 1.0; } boolean g(double a, double b) { return Math.abs(a - b) < 0.001; }",
        ]),

        ("java/stringbuilder-from-char",
        [
            """Object f() { return new StringBuilder("a"); }""",
        ]),

        ("java/self-assignment",
        [
            "void f(int a) { this.a = a; b = c; }",
        ]),

        ("java/single-iteration-loop",
        [
            "int f() { while (a) { if (b) { return 1; } } while (it.hasNext()) { return it.next(); } }",
        ]),

        ("java/identical-operands",
        [
            "boolean f(double a, int b) { return a != a || b == 1 || a.equals(b); }",
        ]),

        ("java/next-in-has-next",
        [
            "public boolean hasNext() { return inner.next() != null || i < 3; }",
        ]),

        ("java/lock-on-value",
        [
            "private final Object a = new Object(); void f() { synchronized (a) { g(); } synchronized (this) { g(); } }",
        ]),

        ("java/repeated-condition",
        [
            "void f(int a) { if (a == 1) { g(); } else if (a == 2) { h(); } if (a == 1) { g(); } }",
        ]),

        ("java/class-compared-by-name",
        [
            """boolean f(Object a) { return a.getClass() == B.class || a.getName().equals("b"); }""",
        ]),

        ("java/externalizable-without-constructor",
        [
            "class A implements Externalizable { public A() { } A(int a) { } }",
        ]),

        ("java/wrong-serialization-signature",
        [
            "class A implements Serializable { private void readObject(ObjectInputStream in) { } protected Object readResolve() { return this; } }",
        ]),

        ("java/unchecked-equals-cast",
        [
            "class A { public boolean equals(Object o) { if (!(o instanceof A)) { return false; } A a = (A) o; return a.b == b; } }",
        ]),

        ("java/invalid-date-value",
        [
            "Object f() { return LocalDate.of(2024, 12, 31); }",
        ]),

        ("java/bigdecimal-from-double",
        [
            """Object f() { return new BigDecimal("0.1"); } Object g() { return new BigDecimal(3); }""",
        ]),

        ("java/collection-passed-to-itself",
        [
            "void f(List<String> a, List<String> b) { a.addAll(b); }",
        ]),

        ("java/array-tostring",
        [
            "String f(int[] a, Object b) { return Arrays.toString(a) + b.toString(); }",
        ]),

        ("java/random-not-reused",
        [
            "private final Random random = new Random(); int f() { return random.nextInt(); }",
        ]),

        ("java/pointless-string-operation",
        [
            """String f(String a) { return a.replace("b", "c").substring(1); }""",
        ]),

        ("java/scheduled-pool-without-threads",
        [
            "Object f() { return new ScheduledThreadPoolExecutor(1); }",
        ]),

        ("java/useless-increment",
        [
            "private int n; int f(int i) { i++; return ++i; } int g() { return n++; }",
        ]),

        ("java/thread-without-run",
        [
            "class A extends Thread { public void run() { } } class B { Object f(Runnable r) { return new Thread(r); } }",
        ]),

        ("java/interrupt-swallowed",
        [
            "{ try { a.wait(); } catch (InterruptedException e) { Thread.currentThread().interrupt(); } }",
        ]),

        ("java/finalizers-on-exit",
        [
            "{ Runtime.getRuntime().addShutdownHook(t); }",
        ]),

        ("java/unnecessary-boxing",
        [
            "int f(Integer a) { return a.intValue(); }",
        ]),

        ("java/mixed-boxes-in-ternary",
        [
            "Object f(boolean c, Integer a, Integer b) { return c ? a : b; }",
        ]),

        ("java/unrelated-equals",
        [
            "boolean f(String a, String b, Object c) { return a.equals(b) || a.equals(c); }",
        ]),

        ("java/asymmetric-equals",
        [
            "class A { public boolean equals(Object o) { return o.getClass() == getClass(); } }",
        ]),

        ("java/float-math",
        [
            "void f(double a, float b) { double c = a + b; float d = b + b; }",
        ]),

        ("java/compare-to-min-value",
        [
            "public int compareTo(A o) { return -1; } int g() { return Integer.MIN_VALUE; }",
        ]),

        ("java/double-checked-locking",
        [
            "private static volatile A a; static A f() { if (a == null) { synchronized (B.class) { if (a == null) { a = new A(); } } } return a; }",
        ]),

        ("java/wrong-collection-argument",
        [
            "boolean f(Set<Long> a, List<String> b) { b.remove(0); return a.contains(1L); }",
        ]),

        ("java/useless-shift",
        [
            "long f(int a, long b) { return (long) a << 32 | b >> 40; }",
        ]),

        ("java/cast-after-operation",
        [
            "void f(int days) { long ms = days * 86400000L; long c = 24 * 60; } double g(int a) { return a / 2.0; }",
        ]),

        ("java/compare-result-checked-for-one",
        [
            "boolean f(String a, String b) { return a.compareTo(b) > 0 || a.compareTo(b) == 0; }",
        ]),

        ("java/ignored-result",
        [
            """String f(String a, StringBuilder b) { b.replace(0, 1, "c"); return a.trim(); }""",
        ]),

        ("java/atomic-equals",
        [
            "boolean f(AtomicInteger a, AtomicInteger b) { return a.get() == b.get(); }",
        ]),

        ("java/null-from-tostring",
        [
            """public String toString() { return ""; } String f() { return null; }""",
        ]),

        ("java/mutable-servlet-field",
        [
            """class A extends HttpServlet { private String user; public void init() { user = "a"; } }""",
        ]),

        ("java/proxied-method-not-public",
        [
            "@Transactional public void f() { g(); }",
        ]),

        ("java/thread-as-monitor",
        [
            "void f(Object t) throws Exception { t.wait(); }",
        ]),

        ("java/loop-in-wrong-direction",
        [
            "{ for (int i = 0; i < 10; i++) { g(i); } for (int i = 9; i >= 0; i--) { g(i); } }",
        ]),

        ("java/loop-never-runs",
        [
            "{ for (int i = 0; i < 10; i++) { g(i); } }",
        ]),

        ("java/next-without-exception",
        [
            "class A implements Iterator<String> { public boolean hasNext() { return i < 3; } public String next() { if (!hasNext()) { throw new NoSuchElementException(); } return a[i++]; } }",
        ]),

        ("java/wait-without-lock",
        [
            "synchronized void f() { notifyAll(); } void g() { synchronized (this) { notifyAll(); } }",
        ]),

        ("java/invalid-format-string",
        [
            """String f(String a) { return String.format("%s %d%% %n %1$s", a, 1); } String g(Object[] a) { return String.format("%s %s", a); }""",
        ]),

        ("java/sleep-with-lock",
        [
            "void f() throws Exception { Thread.sleep(10); }",
        ]),

        ("java/lock-on-changing-field",
        [
            "private final Object a = new Object(); void f() { synchronized (a) { g(); } }",
        ]),

        ("java/notify-instead-of-notify-all",
        [
            "synchronized void f() { notifyAll(); } void g() { listener.notify(); }",
        ]),

        ("java/ignored-read",
        [
            "int f(InputStream a, byte[] b) throws IOException { return a.read(b); }",
        ]),

        ("java/abs-of-hash",
        [
            "int f(Object a, Random r) { return Math.floorMod(a.hashCode(), 3) + Math.abs(r.nextInt(3)); }",
        ]),

        ("java/sql-index-zero",
        [
            """void f(Connection c) throws Exception { PreparedStatement p = c.prepareStatement("SELECT a FROM b WHERE c = ?"); p.setInt(1, 0); }""",
        ]),

        ("java/reversed-operator",
        [
            "void f(int a) { a += 1; a = -1; a = +1; a =-1; }",
        ]),

        ("java/repeated-prefix-operator",
        [
            "boolean f(boolean a) { return !a; }",
        ]),

        ("java/optional-null",
        [
            "Optional<String> f() { return Optional.empty(); } String g() { return null; }",
        ]),

        ("java/shared-formatter",
        [
            """private static final DateTimeFormatter A = DateTimeFormatter.ISO_DATE; private final SimpleDateFormat b = new SimpleDateFormat("yyyy");""",
        ]),

        ("java/half-synchronized-property",
        [
            "private int a; public synchronized void setA(int v) { a = v; } public synchronized int getA() { return a; }",
        ]),

        ("java/untyped-to-array",
        [
            "String[] f(List<String> a) { return a.toArray(new String[0]); }",
        ]),

        ("java/signed-byte-in-shift",
        [
            "int f(byte[] a) { return (a[0] & 0xff) << 8 | (a[1] & 0xff); }",
        ]),

        ("java/volatile-reference",
        [
            "private volatile boolean a;",
        ]),

        ("java/volatile-increment",
        [
            "private int a; private volatile int b; void f() { a++; b = 2; } synchronized void g() { b++; }",
        ]),

        ("java/assert-with-side-effect",
        [
            """void f(List<String> a) { boolean b = a.remove("b"); assert b; }""",
        ]),

        ("java/double-brace-initialization",
        [
            """Object f() { return Map.of("a", "b"); }""",
        ]),

        ("java/same-branches",
        [
            "{ if (a) { f(); } else { g(); } if (a) { f(); } else if (b) { f(); } int c = d ? 1 : 2; }",
        ]),

        ("java/pointless-size-check",
        [
            "boolean f(List<String> a) { return a.size() > 0; }",
        ]),

        ("java/exception-not-thrown",
        [
            """{ if (a) { throw new IllegalStateException("b"); } }""",
        ]),

        ("java/week-year-format",
        [
            """Object f() { return new SimpleDateFormat("dd/MM/yyyy"); } Object g() { return DateTimeFormatter.ofPattern("YYYY-'W'ww"); }""",
        ]),

        ("java/map-value-replaced",
        [
            """void f(Map<String, String> a) { a.put("b", "c"); a.put("d", "d"); }""",
        ]),

        ("java/accessor-of-another-field",
        [
            "private int a; private int b; int getA() { return a; } int getC() { return b; } void setB(int v) { this.b = v; }",
        ]),

        ("java/iterator-returns-this",
        [
            "class A implements Iterable<String> { public Iterator<String> iterator() { return b.iterator(); } }",
        ]),

        ("java/compare-to-overloaded",
        [
            "class A implements Comparable<A> { public int compareTo(A o) { return 1; } }",
        ]),

        ("java/read-returns-signed-byte",
        [
            "private byte[] a; public int read() { return a[i++] & 0xff; }",
        ]),

        ("java/reference-equality",
        [
            "boolean f(String a, String b, int c) { return a.equals(b) || a == null || c == 1; }",
        ]),

        ("java/thread-local-not-removed",
        [
            "private static final ThreadLocal<String> A = new ThreadLocal<>(); void f() { A.remove(); }",
        ]),

        ("java/computeifabsent-null",
        [
            """void f(Map<String, String> a) { a.computeIfAbsent("b", k -> "c"); }""",
        ]),

        ("java/record-with-array",
        [
            "record A(List<Integer> b) { }",
        ]),

        ("java/record-serialization-ignored",
        [
            "record A(int b) implements Serializable { Object writeReplace() { return this; } }",
        ]),

        ("java/virtual-thread-settings",
        [
            "{ Thread t = Thread.ofPlatform().start(r); t.setPriority(3); }",
        ]),

        ("java/clamp-range",
        [
            "long f(long a) { return Math.clamp(a, 1, 10); }",
        ]),

        ("java/incompatible-mask",
        [
            "boolean f(int a) { return (a & 3) == 2; }",
        ]),

        ("java/zero-mask",
        [
            "int f(int a) { return a & 1; }",
        ]),

        ("java/unsupported-time-unit",
        [
            "Object f(Instant a) { return a.plus(1, ChronoUnit.DAYS); }",
        ]),

        ("java/nan-comparison",
        [
            "boolean f(double a) { return Double.isNaN(a); }",
        ]),

        ("java/bigdecimal-equals",
        [
            "boolean f(BigDecimal a, BigDecimal b) { return a.compareTo(b) == 0; }",
        ]),

        ("java/dot-as-regex",
        [
            """String[] f(String a) { return a.split("\\."); }""",
        ]),

        ("java/subtraction-in-comparator",
        [
            "class A implements Comparable<A> { public int compareTo(A o) { return Integer.compare(b, o.b); } }",
        ]),

        ("java/duplicate-in-immutable-collection",
        [
            """Object f() { return Map.of("a", 1, "b", 1); }""",
        ]),

        ("java/time-zone-by-text",
        [
            """Object f() { return TimeZone.getTimeZone("Europe/Madrid"); } Object g() { return TimeZone.getTimeZone("UTC"); }""",
        ]),

        ("java/content-equals",
        [
            "boolean f(String a, StringBuilder b) { return a.contentEquals(b); }",
        ]),

        ("java/identity-map-with-boxes",
        [
            "private final Map<Class<?>, String> a = new IdentityHashMap<>();",
        ]),

        ("java/message-digest-field",
        [
            """void f() throws Exception { MessageDigest a = MessageDigest.getInstance("SHA-256"); }""",
        ]),

        ("java/get-instance-makes-new",
        [
            "static A getInstance() { return INSTANCE; } static A create() { return new A(); }",
        ]),

        ("java/read-cast-before-check",
        [
            "int f(InputStream a) throws IOException { return a.read(); }",
        ]),

        ("java/seconds-as-timestamp",
        [
            "Object f(int seconds) { return new Date(seconds * 1000L); }",
        ]),

        ("java/scheduled-with-parameters",
        [
            "@Scheduled(fixedRate = 10) void f() { }",
        ]),

        ("java/event-listener-parameters",
        [
            "@EventListener void f(A a) { }",
        ]),

        ("java/async-result",
        [
            "@Async public CompletableFuture<String> f() { return g(); } @Async public void h() { }",
        ]),

        ("java/async-in-configuration",
        [
            "@Component class A { @Async public void f() { } }",
        ]),

        ("java/several-autowired-constructors",
        [
            "class A { @Autowired A(B b) { } A(C c) { } }",
        ]),

        ("java/qualifier-on-bean",
        [
            """@Bean("b") public A f() { return new A(); }""",
        ]),

        ("java/path-variable-mismatch",
        [
            """@GetMapping("/a/{id}") String f(@PathVariable String id) { return id; } @GetMapping("/a/{x}") String g(@PathVariable("x") String id) { return id; }""",
        ]),

        ("java/invalid-spel",
        [
            """@Value("${a.b:#{null}}") private String c;""",
        ]),

        ("java/value-without-expression",
        [
            """@Value("${app.name}") private String c; @Value("classpath:a.json") private Object d;""",
        ]),

        ("java/final-configuration",
        [
            "@Configuration class A { } final class B { }",
        ]),

        ("java/final-entity",
        [
            "@Entity class A { }",
        ]),

        ("java/merge-result-ignored",
        [
            "private EntityManager em; void f(A a) { a = em.merge(a); a.setB(1); em.merge(a); }",
        ]),

        ("java/constraint-on-static",
        [
            "import javax.validation.constraints.NotNull; class A { @NotNull String b; }",
        ]),

        ("java/mixed-persistence-annotations",
        [
            "@Entity class A { @Id private long id; @Column private String b; public String getB() { return b; } }",
        ]),

        ("java/default-package-scan",
        [
            "package a; import org.springframework.boot.autoconfigure.SpringBootApplication; @SpringBootApplication class A { }",
        ]),

        ("java/scoped-controller",
        [
            """@Controller class A { } @Component @Scope("prototype") class B { }""",
        ]),

        ("java/lost-session-attributes",
        [
            """@Controller @SessionAttributes("a") class A { void f(SessionStatus s) { s.setComplete(); } }""",
        ]),

        ("java/not-serializable-in-session",
        [
            """class A { void f(HttpSession s) { s.setAttribute("b", new B()); } static class B implements Serializable { } }""",
        ]),

        ("java/reflection-of-source-annotation",
        [
            "boolean f(Class<?> a) { return a.isAnnotationPresent(Deprecated.class); }",
        ]),

        ("java/changing-set-in-hash",
        [
            "class A { Set<B> a = new HashSet<>(); static class B { public boolean equals(Object o) { return true; } public int hashCode() { return 1; } } }",
        ]),

        ("java/synchronized-dropped-in-override",
        [
            "class A { static class B { synchronized void f() { } } static class C extends B { synchronized void f() { g(); } } }",
        ]),

        ("java/subclass-used-while-loading",
        [
            "class A { static final A B = new A(); static class C extends A { } }",
        ]),

        ("java/insecure-cookie",
        [
            """void f(HttpServletResponse r) { Cookie c = new Cookie("a", b); c.setSecure(true); c.setHttpOnly(true); r.addCookie(c); }""",
        ]),

        ("java/predictable-seed",
        [
            "{ SecureRandom r = new SecureRandom(); int a = r.nextInt(); }",
        ]),

        ("java/predictable-iv",
        [
            "import javax.crypto.spec.*; class A { Object f(SecureRandom r) { byte[] iv = new byte[16]; r.nextBytes(iv); return new IvParameterSpec(iv); } }",
        ]),

        ("java/weak-password-hashing",
        [
            "import javax.crypto.spec.PBEKeySpec; class A { Object f(char[] p, byte[] salt) { return new PBEKeySpec(p, salt, 600000, 256); } }",
        ]),

        ("java/weak-crypto-key",
        [
            """import java.security.*; class A { void f() throws Exception { KeyPairGenerator g = KeyPairGenerator.getInstance("RSA"); g.initialize(2048); } }""",
        ]),

        ("java/weak-tls-protocol",
        [
            """import javax.net.ssl.SSLContext; class A { Object f() throws Exception { return SSLContext.getInstance("TLSv1.2"); } }""",
        ]),

        ("java/unauthenticated-ldap",
        [
            """void f(Hashtable<String, String> e) { e.put(Context.SECURITY_AUTHENTICATION, "simple"); }""",
        ]),

        ("java/ldap-object-deserialization",
        [
            "void f(SearchControls c) { c.setReturningObjFlag(false); }",
        ]),

        ("java/csrf-disabled",
        [
            "void f(HttpSecurity h) throws Exception { h.cors().disable(); h.formLogin(c -> c.disable()); }",
        ]),

        ("java/debug-in-production",
        [
            """{ try { f(); } catch (IOException e) { log.error("a", e); } }""",
        ]),

        ("java/unsafe-jackson-typing",
        [
            "@JsonTypeInfo(use = JsonTypeInfo.Id.NAME) class A { }",
        ]),

        ("java/bean-population",
        [
            """void f(HttpServletRequest q, A a) throws Exception { a.setName(q.getParameter("name")); }""",
        ]),

        ("java/unreachable-security-rule",
        [
            """void f(HttpSecurity h) { h.authorizeRequests().antMatchers("/admin/login").permitAll().antMatchers("/admin/**").authenticated(); }""",
        ]),

        ("java/entity-as-request-body",
        [
            """class A { @PostMapping("/a") void f(@RequestBody B b) { } static class B { } }""",
        ]),

        ("java/permissive-cors",
        [
            """@CrossOrigin(origins = "https://a.example") class A { void f(HttpServletResponse r) { r.setHeader("Access-Control-Allow-Origin", "https://a.example"); } }""",
        ]),

        ("java/template-escaping-disabled",
        [
            "Object f() { return Mustache.compiler().escapeHTML(true); }",
        ]),

        ("java/unsafe-activemq",
        [
            """void f(ActiveMQConnectionFactory a) { a.setTrustedPackages(List.of("a.b")); }""",
        ]),

        ("java/cleartext-protocol",
        [
            """Object f() throws Exception { return new URL("https://api.shop.test/v1"); } String b = "http://www.w3.org/2001/XMLSchema"; Object g() throws Exception { return new URL("http://localhost:8080"); }""",
        ]),

        ("java/public-writable-directory",
        [
            """Object f() { return new File("/opt/app/a.txt"); }""",
        ]),

        ("java/insecure-temp-file",
        [
            """void f() throws IOException { File a = File.createTempFile("b", ""); a.delete(); new File("c").mkdir(); }""",
        ]),

        ("java/world-accessible-file",
        [
            """void f(File a) { a.setWritable(true, true); } Object f() { return PosixFilePermissions.fromString("rwxr-x---"); }""",
        ]),

        ("java/jwt-validation-disabled",
        [
            "Object f(String t) { return Jwts.parser().setSigningKey(k).build().parseClaimsJws(t); }",
        ]),

        ("java/saml-comments",
        [
            "void f(BasicParserPool p) { p.setIgnoreComments(true); }",
        ]),

        ("java/version-disclosure",
        [
            """void f(HttpServletResponse r) { r.setHeader("X-Request-Id", "a"); }""",
        ]),

        ("java/request-size-limit-disabled",
        [
            "void f(CommonsMultipartResolver r) { r.setMaxUploadSize(8000000); }",
        ]),

        ("java/user-enumeration",
        [
            "void f(DaoAuthenticationProvider p) { p.setHideUserNotFoundExceptions(true); }",
        ]),

        ("java/access-decision-always-granted",
        [
            "public boolean hasPermission(Authentication a, Object b, Object c) { return d.contains(a); }",
        ]),

        ("java/session-fixation",
        [
            "void f(HttpSecurity h) throws Exception { h.sessionManagement().sessionFixation().migrateSession(); }",
        ]),

        ("java/xmlrpc-extensions",
        [
            "void f(XmlRpcServerConfigImpl c) { c.setEnabledForExtensions(false); }",
        ]),

        ("java/empty-database-password",
        [
            """Object f(String u, String p) throws Exception { return DriverManager.getConnection(u, "a", p); }""",
        ]),

        ("java/session-id-from-request",
        [
            "String f(HttpServletRequest q) { return q.getSession().getId(); }",
        ]),

        ("java/custom-crypto",
        [
            "class A { MessageDigest b; }",
        ]),

        ("java/route-without-method",
        [
            """@RequestMapping(value = "/a", method = RequestMethod.POST) void f() { } @GetMapping("/b") void g() { }""",
        ]),

        ("java/command-from-path",
        [
            """Object f() { return new ProcessBuilder("/usr/bin/git", "status"); }""",
        ]),

        ("java/regex-dos",
        [
            """boolean f(String a) { return a.matches("b+c"); }""",
        ]),

        ("java/hardcoded-ip",
        [
            """String a = "127.0.0.1"; String b = "1.2.3.4"; String c = "10.1.2.300"; String d = "255.255.255.0";""",
        ]),

        ("java/log-injection",
        [
            """void f(HttpServletRequest q) { log.info("a {}", 1); }""",
        ]),

        ("java/case-insensitive-unicode-regex",
        [
            """Pattern a = Pattern.compile("é", Pattern.CASE_INSENSITIVE | Pattern.UNICODE_CASE); Pattern b = Pattern.compile("e", Pattern.CASE_INSENSITIVE);""",
        ]),

        ("java/possessive-quantifier-fails",
        [
            """Pattern a = Pattern.compile("b\\d++c"); Pattern b = Pattern.compile(".*+");""",
        ]),

        ("java/regex-boundary-never-matches",
        [
            """Pattern a = Pattern.compile("^b$"); Pattern b = Pattern.compile("\\$b"); Pattern c = Pattern.compile("[a-z$b]|[a^]");""",
        ]),

        ("java/regex-group-missing",
        [
            """Pattern a = Pattern.compile("(b)\\1");""",
        ]),

        ("java/regex-named-group-missing",
        [
            """private static final Pattern P = Pattern.compile("(?<year>\\d+)"); String f(String a) { Matcher m = P.matcher(a); return m.group("year"); }""",
        ]),

        ("java/replacement-group-missing",
        [
            """String f(String a) { return a.replaceAll("(b)", "$1").replaceAll("c", "\\$1"); }""",
        ]),

        ("java/regex-in-loop",
        [
            """private static final Pattern P = Pattern.compile("b+"); boolean f(String a) { return P.matcher(a).matches(); }""",
        ]),

        ("java/replace-all-without-regex",
        [
            """String f(String a) { return a.replaceAll("b+", "c").replace("d", "e"); }""",
        ]),

        ("java/lazy-dot-before-delimiter",
        [
            """Pattern a = Pattern.compile("<[^>]+>");""",
        ]),

        ("java/test-without-assertion",
        [
            "@Test void f() { assertEquals(1, g()); }",
        ]),

        ("java/ignored-test",
        [
            """@Test @Disabled("Needs a database") void f() { }""",
        ]),

        ("java/test-class-without-tests",
        [
            "class OrderTest { @Test void f() { } }",
        ]),

        ("java/sleep-in-test",
        [
            "void f() throws Exception { Thread.sleep(100); }",
        ]),

        ("java/constant-assertion",
        [
            "@Test void f() { assertTrue(a.b()); assertEquals(1, c); }",
        ]),

        ("java/incomplete-assertion",
        [
            "@Test void f() { assertThat(a).isTrue(); verify(b).c(); assertThat(a, is(b)); }",
        ]),

        ("java/swapped-assertion-arguments",
        [
            """@Test void f() { assertEquals(1, g()); assertEquals("a", g()); }""",
        ]),

        ("java/assertion-of-itself",
        [
            "@Test void f() { assertEquals(a, b); } @Test void equalsItself() { assertEquals(a, a); }",
        ]),

        ("java/several-calls-in-assert-throws",
        [
            "@Test void f() { a.b(); assertThrows(IOException.class, () -> a.c()); }",
        ]),

        ("java/assert-throws-by-hand",
        [
            "@Test void f() { assertThrows(IOException.class, () -> a.b()); }",
        ]),

        ("java/assertion-swallowed-by-catch",
        [
            "@Test void f() { try { assertEquals(1, g()); } catch (IOException e) { h(); } }",
        ]),

        ("java/nested-test-class",
        [
            "class A { @Nested class B { @Test void f() { } } }",
        ]),

        ("java/test-not-run",
        [
            "@Test void f() { g(); }",
        ]),

        ("java/assertj-description-too-late",
        [
            """@Test void f() { assertThat(a).as("b").isTrue(); }""",
        ]),

        ("java/assertion-in-production",
        [
            "import static org.junit.Assert.assertTrue; class A { @Test void f() { assertTrue(b()); } }",
        ]),

        ("java/competing-test-annotations",
        [
            "@ParameterizedTest @ValueSource(ints = 1) void f(int a) { }",
        ]),

        ("java/mocks-not-initialized",
        [
            "@ExtendWith(MockitoExtension.class) class A { @Mock B b; @Test void f() { b.c(); } }",
        ]),

        ("java/mixed-argument-matchers",
        [
            "@Test void f() { verify(a).b(any(), eq(1)); verify(a).c(1, 2); }",
        ]),

        ("java/superfluous-eq-matcher",
        [
            "@Test void f() { verify(a).b(1, 2); verify(a).b(any(), eq(2)); }",
        ]),

        ("java/lifecycle-method-twice",
        [
            "class A { @BeforeEach void f() { } @AfterEach void g() { } }",
        ]),

        ("java/assert-in-test",
        [
            "void f() { assert a == 1; }",
        ]),

        ("java/mixed-junit-versions",
        [
            "import org.junit.Before; import org.junit.Test; class A { @Before public void f() { } @Test public void g() { } }",
        ]),

        ("java/random-test-data",
        [
            "@Test void f() { int a = new Random(1).nextInt(3); }",
        ]),

        ("java/current-time-in-test",
        [
            "@Test void f() { LocalDate a = LocalDate.of(2024, 1, 1); }",
        ]),

        ("java/too-many-assertions",
        [
            "@Test void f() { assertTrue(a); assertTrue(b); }",
        ]),

        ("java/public-junit5-test",
        [
            "@Test void f() { g(); }",
        ]),

        ("java/roundabout-assertion",
        [
            "@Test void f() { assertEquals(b, a); assertThat(a).hasSize(3); assertTrue(a.b()); }",
        ]),

        ("java/test-without-annotation",
        [
            "class A { @Test public void testB() { } @Test public void testC() { } }",
        ]),

        ("java/invalid-regex",
        [
            """Pattern a = Pattern.compile("(b)");""",
        ]),

        ("java/regex-matches-nothing-repeated",
        [
            """Pattern a = Pattern.compile("(?:b+c?)*");""",
        ]),

        ("java/complex-regex",
        [
            """Pattern a = Pattern.compile("^\\d+$");""",
        ]),

        ("java/mixed-regex-anchors",
        [
            """Pattern a = Pattern.compile("^(?:b|c)$"); Pattern b = Pattern.compile("^b|^c"); Pattern c = Pattern.compile("^\\s+|\\s+$");""",
        ]),

        ("java/combined-character-in-class",
        [
            """Pattern a = Pattern.compile("(?:👍🏽)"); Pattern b = Pattern.compile("[é]");""",
        ]),

        ("java/duplicate-in-regex-class",
        [
            """Pattern a = Pattern.compile("[a-z_]");""",
        ]),

        ("java/useless-lazy-quantifier",
        [
            """Pattern a = Pattern.compile("b.*?c");""",
        ]),

        ("java/regex-single-character-alternatives",
        [
            """Pattern a = Pattern.compile("[bcd]"); Pattern b = Pattern.compile("(?:bc|d)");""",
        ]),

        ("java/empty-regex-alternative",
        [
            """Pattern a = Pattern.compile("(?:b|c)");""",
        ]),

        ("java/repeated-spaces-in-regex",
        [
            """Pattern a = Pattern.compile("b {3}c");""",
        ]),

        ("java/empty-regex-group",
        [
            """Pattern a = Pattern.compile("b\\(\\)");""",
        ]),

        ("java/verbose-regex",
        [
            """Pattern a = Pattern.compile("\\d+"); Pattern b = Pattern.compile("[0-9a-f]");""",
        ]),

        ("java/regex-single-character-class",
        [
            """Pattern a = Pattern.compile("bc"); Pattern b = Pattern.compile("[.]"); Pattern c = Pattern.compile("[^b]");""",
        ]),

        ("java/method-naming",
        [
            "void doIt() { }",
        ]),

        ("java/type-naming",
        [
            "class MyClass { }",
        ]),

        ("java/constant-naming",
        [
            "private static final int MAX_SIZE = 3; private static final long serialVersionUID = 1L;",
        ]),

        ("java/variable-naming",
        [
            "private static final Object LOG = a; void f() { int myCount = 1; }",
        ]),

        ("java/package-naming",
        [
            "package a.mypackage; class A { }",
        ]),

        ("java/member-names-alike",
        [
            "class A { void setUp() { } void setUp(int a) { } }",
        ]),

        ("java/method-named-like-class",
        [
            "class A { A() { } void b() { } }",
        ]),

        ("java/restricted-name",
        [
            "void f() { int allowed = 1; } void record() { }",
        ]),

        ("java/misleading-exception-name",
        [
            "class OrderException extends RuntimeException { }",
        ]),

        ("java/name-of-parent",
        [
            "class MyDate extends java.util.Date { }",
        ]),

        ("java/boolean-method-naming",
        [
            "boolean isOpen() { return a; }",
        ]),

        ("java/file-too-long",
        [
            "class A { }",
        ]),

        ("java/method-too-long",
        [
            "class A { void f() { } }",
        ]),

        ("java/lambda-too-long",
        [
            "class A { void f() { g(() -> { }); } }",
        ]),

        ("java/too-many-parameters",
        [
            "void f(int a, int b) { }",
        ]),

        ("java/too-many-members",
        [
            "class A { int a1; void b() { } }",
        ]),

        ("java/complex-condition",
        [
            "boolean f() { return a && b; }",
        ]),

        ("java/deep-nesting",
        [
            "{ if (a) { for (;;) { while (b) { d(); } } } }",
        ]),

        ("java/cognitive-complexity",
        [
            "{ if (a) { b(); } else if (c) { d(); } }",
        ]),

        ("java/cyclomatic-complexity",
        [
            "boolean f() { return a && b; }",
        ]),

        ("java/too-many-returns",
        [
            "int f() { if (a) { return 1; } return 4; }",
        ]),

        ("java/too-many-switch-cases",
        [
            "{ switch (a) { case 1: break; default: b(); } }",
        ]),

        ("java/long-switch-case",
        [
            "{ switch (a) { case 1: b(); break; } }",
        ]),

        ("java/duplicate-string-literal",
        [
            """{ f("hello"); f("hello"); f("a"); f("a"); f("a"); f("a"); }""",
        ]),

        ("java/deep-inheritance",
        [
            "class A { static class B { } static class C extends B { } }",
        ]),

        ("java/console-output",
        [
            """{ log.info("a"); } public static void main(String[] a) { System.out.println("a"); }""",
        ]),

        ("java/unused-label",
        [
            "{ a: for (;;) { for (;;) { break a; } } }",
        ]),

        ("java/label",
        [
            "{ for (;;) { break; } }",
        ]),

        ("java/collapsible-if",
        [
            "{ if (a) { if (b) { c(); } else { d(); } } if (a) { if (b) { c(); } d(); } }",
        ]),

        ("java/unused-private-member",
        [
            "private int a; int f() { return a; } private void g() { } void h() { g(); }",
        ]),

        ("java/unused-local",
        [
            "int f() { int a = 1; return a; }",
        ]),

        ("java/unused-parameter",
        [
            "private void f(int a) { g(a); } void h(int a) { }",
        ]),

        ("java/unused-type-parameter",
        [
            "<T> T f(T a) { return a; }",
        ]),

        ("java/unused-import",
        [
            "import java.util.List; class A { List<String> b; }",
        ]),

        ("java/unused-throws",
        [
            "void f() throws IOException, SQLException { g(); }",
        ]),

        ("java/redundant-parentheses",
        [
            "int f() { while ((a = b()) != 1) { } return (a + b) * c; }",
        ]),

        ("java/finalize-overridden",
        [
            "public void close() { a.close(); }",
        ]),

        ("java/empty-statement",
        [
            "{ a(); for (;;) { b(); } }",
        ]),

        ("java/shadowed-field",
        [
            "class A { private int b; void f() { int c = 1; g(c); } void setB(int b) { this.b = b; } }",
        ]),

        ("java/utility-class-constructor",
        [
            "class A { private A() { } static int a() { return 1; } static int b() { return 2; } }",
        ]),

        ("java/general-exception-thrown",
        [
            """{ throw new IllegalStateException("a"); }""",
        ]),

        ("java/assignment-in-expression",
        [
            "{ a = b(); while ((a = b()) != 1) { c(); } a = d = 1; }",
        ]),

        ("java/deprecated-without-explanation",
        [
            "/** @deprecated use g */ @Deprecated void f() { }",
        ]),

        ("java/modifier-order",
        [
            "public static void f() { }",
        ]),

        ("java/redundant-boolean-literal",
        [
            "boolean f(boolean a, Boolean b) { return a || b == true; }",
        ]),

        ("java/if-returning-booleans",
        [
            "boolean f() { if (a > 1) { b(); return true; } return false; }",
        ]),

        ("java/literal-on-the-right",
        [
            """boolean f(String a) { return "b".equals(a); }""",
        ]),

        ("java/todo-comment",
        [
            "void f() { /* done */ }",
        ]),

        ("java/nested-try",
        [
            "{ try { a(); } catch (IOException e) { try { b(); } catch (Exception f) { c(); } } }",
        ]),

        ("java/exit-call",
        [
            "class A { public static void main(String[] a) { System.exit(1); } }",
        ]),

        ("java/old-collection",
        [
            "{ Object a = new ArrayList<String>(); }",
        ]),

        ("java/count-instead-of-empty",
        [
            "boolean f(List<String> a) { return a.isEmpty() || a.size() == 1; }",
        ]),

        ("java/case-changed-for-comparison",
        [
            "boolean f(String a, String b) { return a.equalsIgnoreCase(b); }",
        ]),

        ("java/boxed-only-for-tostring",
        [
            """String f(int a) { return String.valueOf(a) + "" + a; }""",
        ]),

        ("java/missing-override",
        [
            """@Override public String toString() { return "a"; }""",
        ]),

        ("java/mutable-exception-field",
        [
            "class AException extends Exception { private final int code = 1; }",
        ]),

        ("java/swallowed-exception",
        [
            """{ try { a(); } catch (IOException e) { throw new IllegalStateException("b", e); } }""",
        ]),

        ("java/null-collection-returned",
        [
            "List<String> f() { return List.of(); } @Nullable List<String> g() { return null; }",
        ]),

        ("java/instance-initializer",
        [
            "class A { static int b; static { b = 1; } }",
        ]),

        ("java/error-caught",
        [
            "{ try { a(); } catch (IOException e) { b(); } }",
        ]),

        ("java/clone-without-cloneable",
        [
            "class A implements Cloneable { public Object clone() throws CloneNotSupportedException { return super.clone(); } }",
        ]),

        ("java/useless-override",
        [
            "@Override protected void f(int a) { super.f(a + 1); }",
        ]),

        ("java/empty-method",
        [
            "class A { void f() { /* nothing to do */ } A() { } } abstract class B { void f() { } }",
        ]),

        ("java/sun-package",
        [
            "import com.sun.net.httpserver.HttpServer; class A { }",
        ]),

        ("java/exception-type-test",
        [
            "{ try { a(); } catch (IOException e) { b(); } }",
        ]),

        ("java/error-extended",
        [
            "class A extends RuntimeException { }",
        ]),

        ("java/array-brackets-on-name",
        [
            "private int[] a;",
        ]),

        ("java/nested-block",
        [
            "{ if (a) { b(); } }",
        ]),

        ("java/high-coupling",
        [
            "class A { A1 a1; A2 a2; }",
        ]),

        ("java/missing-braces",
        [
            "{ if (a) { b(); } else if (c) { d(); } }",
        ]),

        ("java/comparable-without-equals",
        [
            "class A implements Comparable<A> { public int compareTo(A o) { return 0; } public boolean equals(Object o) { return true; } }",
        ]),

        ("java/constant-interface",
        [
            "interface A { int B = 1; void c(); }",
        ]),

        ("java/gc-collect",
        [
            "{ a.gc(); }",
        ]),

        ("java/label-in-switch",
        [
            "{ switch (a) { case 1: b(); break; case 2: c(); } }",
        ]),

        ("java/commented-out-code",
        [
            "class A { void f() { \n// Sends the order (again).\n c(); } }",
        ]),

        ("java/else-if-without-else",
        [
            "{ if (a) { b(); } else if (c) { d(); } else { e(); } if (f) { g(); } }",
        ]),

        ("java/for-as-while",
        [
            "{ for (int i = 0; i < 3; i++) { b(); } for (;;) { c(); } }",
        ]),

        ("java/loop-counter-changed",
        [
            "{ for (int i = 0; i < 3; i++) { b(i); } }",
        ]),

        ("java/loop-updates-other-variable",
        [
            "{ for (int i = 0; i < 10; i++) { b(); } }",
        ]),

        ("java/switch-fall-through",
        [
            "{ switch (a) { case 1: case 2: c(); break; case 3: d(); break; default: e(); } }",
        ]),

        ("java/small-switch",
        [
            "{ switch (a) { case 1: b(); break; case 2: d(); break; default: c(); } }",
        ]),

        ("java/suppressed-warning",
        [
            "@Override void f() { }",
        ]),

        ("java/switch-without-default",
        [
            "{ switch (a) { case 1: b(); break; default: c(); } }",
        ]),

        ("java/logger-declaration",
        [
            "import org.slf4j.Logger; class A { private static final Logger LOG = LoggerFactory.getLogger(A.class); }",
        ]),

        ("java/several-loggers",
        [
            """import org.slf4j.Logger; class A { static Logger a = LoggerFactory.getLogger(A.class); static Logger audit = LoggerFactory.getLogger("audit"); }""",
        ]),

        ("java/logger-of-another-class",
        [
            "class A { static Object a = LoggerFactory.getLogger(A.class); }",
        ]),

        ("java/octal-literal",
        [
            "int a = 0; int b = 10;",
        ]),

        ("java/concrete-collection-type",
        [
            "public List<String> f() { return a; } private ArrayList<String> g() { return a; }",
        ]),

        ("java/several-loop-exits",
        [
            "{ for (;;) { if (a) { break; } c(); } }",
        ]),

        ("java/mutable-public-field",
        [
            "class A { private int b; public static final int C = 1; void f() { } }",
        ]),

        ("java/locale-dependent-case",
        [
            "String f(String a) { return a.toLowerCase(Locale.ROOT); }",
        ]),

        ("java/wildcard-return-type",
        [
            "public List<A> f() { return a; } public Class<?> g() { return b; }",
        ]),

        ("java/value-returned-at-once",
        [
            "int f() { int a = b(); c(a); return a; }",
        ]),

        ("java/raw-empty-collection",
        [
            "Object f() { return Collections.emptyList(); }",
        ]),

        ("java/block-lambda",
        [
            "{ f(x -> x + 1); }",
        ]),

        ("java/anonymous-class-as-lambda",
        [
            "Runnable f() { return () -> g(); }",
        ]),

        ("java/parenthesized-lambda-parameter",
        [
            "{ f(x -> x + 1); f((x, y) -> x + y); }",
        ]),

        ("java/lambda-as-method-reference",
        [
            "{ f(this::g); f(x -> g(x, 1)); }",
        ]),

        ("java/enum-map",
        [
            "class A { enum B { C } Map<B, String> d = new EnumMap<>(B.class); }",
        ]),

        ("java/string-concatenation-in-loop",
        [
            """String f(List<String> a) { StringBuilder b = new StringBuilder(); for (String c : a) { b.append(c); String d = ""; d += c; } return b.toString(); }""",
        ]),

        ("java/several-declarations",
        [
            "{ int a; int b; for (int i = 0, j = 1; i < j; i++) { c(); } }",
        ]),

        ("java/npe-thrown",
        [
            """{ throw new IllegalArgumentException("a"); }""",
        ]),

        ("java/virtual-call-in-constructor",
        [
            "class A { A() { b(); } private void b() { } }",
        ]),

        ("java/nested-switch",
        [
            "{ switch (a) { case 1: c(); } }",
        ]),

        ("java/wait-on-condition",
        [
            "void f(Condition a) throws Exception { a.await(); }",
        ]),

        ("java/overwritten-assignment",
        [
            "void f() { int a = 0; a = c(); d(a); }",
        ]),

        ("java/redundant-tostring",
        [
            "String f(Object a) { return a.toString(); }",
        ]),

        ("java/duplicate-branch",
        [
            "{ if (a) { b(); c(); } else if (d) { b(); e(); } }",
        ]),

        ("java/redundant-cast",
        [
            "Object f(Object a) { return (String) a; }",
        ]),

        ("java/redundant-supertype",
        [
            "class A extends B { }",
        ]),

        ("java/inverted-boolean-check",
        [
            "boolean f() { return a != b || !(c && d); }",
        ]),

        ("java/default-encoding",
        [
            "byte[] f(String a) { return a.getBytes(StandardCharsets.UTF_8); }",
        ]),

        ("java/not-serializable-field",
        [
            "class A implements Serializable { private B b; static class B implements Serializable { } }",
        ]),

        ("java/several-types-in-file",
        [
            "class A { static class B { } }",
        ]),

        ("java/missing-serial-version",
        [
            "class A implements Serializable { private static final long serialVersionUID = 1L; }",
        ]),

        ("java/inner-serializable-class",
        [
            "class A { static class B implements Serializable { } }",
        ]),

        ("java/undisposed-local",
        [
            "void f(File a) throws IOException { try (FileInputStream b = new FileInputStream(a)) { b.read(); } } InputStream g(File a) throws IOException { InputStream b = new FileInputStream(a); return b; }",
        ]),

        ("java/empty-class",
        [
            "class A extends B { } class C { int a; }",
        ]),

        ("java/url-in-hash",
        [
            "private Set<URI> a;",
        ]),

        ("java/needless-constructor",
        [
            "Object f(char[] a) { return new String(a); } Object g() { return Integer.valueOf(1); }",
        ]),

        ("java/object-only-for-class",
        [
            "Object f() { return A.class; } Object g() { return new A() { }.getClass(); }",
        ]),

        ("java/log-and-rethrow",
        [
            """{ try { a(); } catch (IOException e) { throw new IllegalStateException("b", e); } }""",
        ]),

        ("java/random-double-as-int",
        [
            "int f(Random a) { return a.nextInt(10); }",
        ]),

        ("java/old-date-class",
        [
            "Object f() { return Instant.now(); }",
        ]),

        ("java/identical-catches",
        [
            "{ try { a(); } catch (IOException | SQLException e) { b(e); } }",
        ]),

        ("java/long-number-without-underscores",
        [
            "int a = 1_000_000; int b = 10000;",
        ]),

        ("java/protected-in-final",
        [
            "final class A { private int b; } class C { protected int d; }",
        ]),

        ("java/equals-not-overridden",
        [
            "class A { static class B { public boolean equals(Object o) { return true; } } static class C extends B { void d() { } } }",
        ]),

        ("java/non-short-circuit",
        [
            "boolean f(String a, int b) { return a != null && a.isEmpty() || (b & 3) == 1; }",
        ]),

        ("java/pointless-math",
        [
            "double f(double a) { return Math.floor(a); }",
        ]),

        ("java/switch-instead-of-if-chain",
        [
            "{ if (a == 1) { b(); } else if (a == 2) { c(); } }",
        ]),

        ("java/modulus-equality",
        [
            "boolean f(int a) { return a % 2 != 0; }",
        ]),

        ("java/collect-with-add",
        [
            "void f(List<String> a) { b = a.stream().map(c -> c).toList(); }",
        ]),

        ("java/wildcard-import",
        [
            "import java.util.List; class A { List<String> b; }",
        ]),

        ("java/static-through-object",
        [
            "void f() throws Exception { Thread.sleep(10); }",
        ]),

        ("java/catch-all",
        [
            "{ try { a(); } catch (IOException e) { b(e); } }",
        ]),

        ("java/swapped-arguments",
        [
            "void resize(int width, int height) { } void f(int width, int height) { resize(width, height); }",
        ]),

        ("java/linear-collection-call",
        [
            "void f(List<String> a, Set<String> b) { for (String c : a) { if (b.contains(c)) { d(); } } }",
        ]),

        ("java/wait-without-loop",
        [
            "synchronized void f() throws Exception { while (!a) { wait(); } }",
        ]),

        ("java/missing-diamond",
        [
            "private List<String> a = new ArrayList<>();",
        ]),

        ("java/boolean-parameter",
        [
            "public void f(boolean a) { b(a); }",
        ]),

        ("java/delete-on-exit",
        [
            "void f(File a) { a.delete(); }",
        ]),

        ("java/could-be-static",
        [
            "class A { private int b; private int f(int a) { return a + b; } }",
        ]),

        ("java/redundant-modifier",
        [
            "interface A { void b(); } class C { enum D { E } }",
        ]),

        ("java/exposed-array",
        [
            "private int[] a; public int[] getA() { return a.clone(); }",
        ]),

        ("java/shadowed-parent-field",
        [
            "class A { static class B { private int c; } static class D extends B { int c; } }",
        ]),

        ("java/thread-as-runnable",
        [
            "void f(ExecutorService e) { e.submit(r); }",
        ]),

        ("java/utility-class-created",
        [
            "class A { Object f() { return new B(); } static class B { void c() { } } }",
        ]),

        ("java/synchronized-on-lock",
        [
            "private final Lock a = new ReentrantLock(); void f() { a.lock(); try { b(); } finally { a.unlock(); } }",
        ]),

        ("java/unsafe-lazy-field",
        [
            "private static A a; static synchronized A f() { if (a == null) { a = new A(); } return a; }",
        ]),

        ("java/null-boolean",
        [
            "Boolean f() { return false; } @Nullable Boolean g() { return null; }",
        ]),

        ("java/log-template-not-constant",
        [
            """void f(String a) { log.debug("b {}", a); }""",
        ]),

        ("java/synchronized-read-object",
        [
            "private void readObject(ObjectInputStream a) { }",
        ]),

        ("java/misleading-indentation",
        [
            "class A { void f() { \n  if (a)\n    b();\n  c();\n } }",
        ]),

        ("java/index-of-positive",
        [
            """boolean f(String a) { return a.indexOf("b") >= 0; }""",
        ]),

        ("java/thread-started-in-constructor",
        [
            "class A { void c() { new Thread(b).start(); } }",
        ]),

        ("java/inner-class-could-be-static",
        [
            "class A { int b; class C { int d() { return b; } } static class E { int f; } }",
        ]),

        ("java/static-written-by-instance",
        [
            "private static int a; static void f() { a++; } private int b; void g() { b++; }",
        ]),

        ("java/assertion-without-message",
        [
            """@Test void f() { assertTrue(a, "a must be set"); }""",
        ]),

        ("java/useless-catch",
        [
            "{ try { a(); } catch (IOException e) { throw e; } catch (Exception e) { b(); } }",
        ]),

        ("java/key-set-lookup",
        [
            "void f(Map<String, String> a) { for (Map.Entry<String, String> b : a.entrySet()) { c(b); } }",
        ]),

        ("java/unicode-escape",
        [
            """String a = "café"; String b = "\u200b";""",
        ]),

        ("java/reflection-of-private-members",
        [
            "void f(Field a) { a.setAccessible(false); }",
        ]),

        ("java/array-copied-by-loop",
        [
            "void f(int[] a, int[] b) { for (int i = 0; i < a.length; i++) { b[i] = a[i] + 1; } }",
        ]),

        ("java/thread-group",
        [
            "Object f() { return Executors.newFixedThreadPool(2); }",
        ]),

        ("java/concatenation-in-append",
        [
            """void f(StringBuilder a, String b) { a.append("c").append(b); a.append(1 + 2); }""",
        ]),

        ("java/default-field-initializer",
        [
            "private int a = 1; private final boolean b = false; private Integer c = 0;",
        ]),

        ("java/unused-stringbuilder",
        [
            "String f(String a) { StringBuilder b = new StringBuilder(); b.append(a); return b.toString(); }",
        ]),

        ("java/mutable-enum",
        [
            "enum A { B(1); private final int c; A(int c) { this.c = c; } }",
        ]),

        ("java/nested-ternary",
        [
            "int f() { return a ? 1 : 2; }",
        ]),

        ("java/this-escapes-constructor",
        [
            "class A { void c(B b) { b.add(this); } }",
        ]),

        ("java/constant-method",
        [
            "private int f() { return a; } @Override public int g() { return 3; }",
        ]),

        ("java/optional-parameter",
        [
            "Optional<String> f(String a) { return b; }",
        ]),

        ("java/redundant-jump",
        [
            "void f() { if (a) { return; } b(); }",
        ]),

        ("java/boxed-array-stream",
        [
            "Object f(String[] a) { return Arrays.stream(a); }",
        ]),

        ("java/stream-for-each",
        [
            "void f(List<String> a) { a.forEach(b -> c(b)); }",
        ]),

        ("java/raw-type",
        [
            "private List<String> a;",
        ]),

        ("java/stream-peek",
        [
            "void f(Deque<String> a) { a.peek(); }",
        ]),

        ("java/redundant-varargs-array",
        [
            """Object f() { return Arrays.asList("a", "b"); }""",
        ]),

        ("java/joined-conditionals",
        [
            "class A { void f() { if (a) {\n b();\n }\n if (c) {\n d();\n } } }",
        ]),

        ("java/roundabout-stream",
        [
            "boolean f(List<String> a) { return a.stream().anyMatch(b -> c(b)); }",
        ]),

        ("java/file-delete",
        [
            "void f(File a) throws IOException { Files.delete(a.toPath()); }",
        ]),

        ("java/thread-local-initial-value",
        [
            """private static final Object A = ThreadLocal.withInitial(() -> "a");""",
        ]),

        ("java/redundant-close",
        [
            "void f() throws Exception { try (InputStream a = b()) { c(a); } }",
        ]),

        ("java/identical-methods",
        [
            "class A { void f() {\n a();\n b();\n c();\n } void g() {\n a();\n c();\n b();\n } }",
        ]),

        ("java/null-check-with-instanceof",
        [
            "boolean f(Object a, Object b) { return a != null && b instanceof String; }",
        ]),

        ("java/assert-on-argument",
        [
            "private void f(String a) { assert a != null; b(a); }",
        ]),

        ("java/hex-without-padding",
        [
            """void f(StringBuilder a, byte b) { a.append(String.format("%02x", b)); }""",
        ]),

        ("java/request-mapping-variant",
        [
            """@GetMapping("/a") void f() { }""",
        ]),

        ("java/default-case-in-the-middle",
        [
            "{ switch (a) { case 1: b(); break; case 2: d(); break; default: c(); } }",
        ]),

        ("java/enum-equals",
        [
            "class A { enum B { C } boolean f(B a) { return B.C == a; } }",
        ]),

        ("java/substring-before-search",
        [
            """boolean f(String a) { return a.startsWith("b", 3); }""",
        ]),

        ("java/nullable-primitive",
        [
            "@Nullable Integer f() { return null; }",
        ]),

        ("java/guava-instead-of-java",
        [
            "import java.util.Optional; class A { Optional<String> b; }",
        ]),

        ("java/jdbc-driver-loading",
        [
            """{ Class.forName("a.b.Plugin"); }""",
        ]),

        ("java/final-type-bound",
        [
            "private List<? extends Number> a;",
        ]),

        ("java/type-parameter-shadowed",
        [
            "class A<T> { <U> void f(U a, T b) { } }",
        ]),

        ("java/remove-in-loop",
        [
            "void f(List<String> a) { a.removeIf(c -> b(c)); for (int i = a.size() - 1; i >= 0; i--) { a.remove(i); } }",
        ]),

        ("java/public-abstract-constructor",
        [
            "abstract class A { protected A() { } }",
        ]),

        ("java/pattern-matching-instanceof",
        [
            "void f(Object a) { if (a instanceof String b) { c(b); } }",
        ]),

        ("java/class-is-instance",
        [
            "boolean f(Object a, Class<?> b) { return b.isInstance(a); }",
        ]),

        ("java/stream-to-list",
        [
            "Object f(List<String> a) { return a.stream().toList(); }",
        ]),

        ("java/redundant-record-member",
        [
            "record A(int b) { public int b() { return b + 1; } }",
        ]),

        ("java/record-getter",
        [
            "record A(int b) { int twice() { return b * 2; } }",
        ]),

        ("java/field-injection",
        [
            "private final A a = b();",
        ]),

        ("java/proxied-self-call",
        [
            "class A { @Transactional void f() { g(); } @Transactional public void g() { } }",
        ]),

        ("java/optional-primitive-parameter",
        [
            """void f(@RequestParam(required = false) Integer a, @RequestParam(required = false, defaultValue = "1") int b) { }""",
        ]),

        ("java/redundant-response-body",
        [
            """@Controller class A { @ResponseBody @GetMapping("/a") String f() { return "a"; } }""",
        ]),

        ("java/rest-controller",
        [
            "@RestController class A { }",
        ]),

        ("java/redundant-autowired",
        [
            "class A { A(B b) { } }",
        ]),

        ("java/generic-component",
        [
            "@Service class OrderService { } @Component class Clock { }",
        ]),

        ("java/injected-static-field",
        [
            "@Autowired private A a;",
        ]),

        ("java/cacheable-and-cache-put",
        [
            """@Cacheable("a") public A f() { return b; }""",
        ]),

        ("java/cache-on-interface",
        [
            """class A { @Cacheable("a") public B f() { return b; } }""",
        ]),

        ("java/init-binder-result",
        [
            "@InitBinder void f(WebDataBinder a) { }",
        ]),

        ("java/page-without-pageable",
        [
            "import org.springframework.data.domain.Page; interface A extends JpaRepository<B, Long> { Page<B> findByC(String c, Pageable p); }",
        ]),

        ("java/eager-fetch",
        [
            "@OneToMany(fetch = FetchType.LAZY) private List<A> a;",
        ]),

        ("java/one-to-many-without-owner",
        [
            """@OneToMany(mappedBy = "b") private List<A> a;""",
        ]),

        ("java/select-all",
        [
            """String a = "SELECT c FROM b";""",
        ]),

        ("java/prepared-statement-in-loop",
        [
            """void f(Connection a) throws Exception { PreparedStatement b = a.prepareStatement("SELECT b FROM c"); for (int i = 0; i < 3; i++) { b.execute(); } }""",
        ]),

        ("java/lowercase-long-suffix",
        [
            "long a = 10L;",
        ]),

        ("java/increment-in-expression",
        [
            "void f() { i++; }",
        ]),

        ("java/loop-ends-on-equality",
        [
            "{ for (int i = 0; i < 10; i += 3) { a(); } }",
        ]),

        ("java/hand-written-constant",
        [
            "double f(double a) { return a * Math.PI; }",
        ]),

        ("java/same-call-in-both-branches",
        [
            "int f() { return a ? g(1) : h(2); }",
        ]),

        ("java/float-from-double",
        [
            "float f() { return 1.5f; }",
        ]),

        ("java/null-safe-equals",
        [
            "boolean f() { return Objects.equals(a, b); }",
        ]),

        ("java/collections-sort",
        [
            "void f(List<String> a) { a.sort(null); }",
        ]),

        ("java/format-without-values",
        [
            """String f(String a) { return String.format("b %s", a); }""",
        ]),

        ("java/optional-of-collection",
        [
            "List<String> f() { return a; }",
        ]),

        ("java/negated-ternary",
        [
            "int f() { return a ? 2 : 1; }",
        ]),

        ("java/field-could-be-final",
        [
            "class A { private int b; void c(int b) { this.b = b; } }",
        ]),

        ("java/array-shorthand",
        [
            "int[] a = { 1 };",
        ]),

        ("java/redundant-qualified-this",
        [
            "class A { int b; class D { int c() { return A.this.b; } } int e() { return this.b; } }",
        ]),

        ("java/list-replaced-by-index",
        [
            "void f(List<String> a) { a.replaceAll(String::trim); }",
        ]),

        ("java/manual-clamp",
        [
            "int f(int a) { return Math.max(0, a); }",
        ]),

        ("java/main-not-started",
        [
            "public static void main(String[] a) { }",
        ]),

        ("java/ignored-pool-maximum",
        [
            "void f(ScheduledThreadPoolExecutor a) { a.setCorePoolSize(3); }",
        ]),

        ("java/float-counter",
        [
            "void f(int a) { a++; }",
        ]),

        ("java/regex-as-text",
        [
            """class C { String[] f(String a) { return a.split("\\."); } String g(String a) { return a.replace(".", ""); } }""",
        ]),

        ("java/wait-with-two-locks",
        [
            "class C { void f() throws Exception { synchronized (a) { while (c) { a.wait(); } } } }",
        ]),

        ("java/assertion-on-empty",
        [
            "class C { @Test void f() { List<String> a = g(); assertThat(a).isNotEmpty().allMatch(b -> b.isBlank()); } }",
        ]),

        ("java/consumer-without-assertion",
        [
            "class C { @Test void f() { assertThat(a).satisfies(b -> assertThat(b.isOpen()).isTrue()); assertThat(a).matches(b -> b.isOpen()); } }",
        ]),

        ("java/value-type-identity",
        [
            "import java.time.LocalDate; class C { boolean f(LocalDate a, LocalDate b) { return a.equals(b) || a == null; } }",
        ]),

        ("java/float-order-by-subtraction",
        [
            "class C { double a; public int compareTo(C o) { return Double.compare(a, o.a); } }",
        ]),

        ("java/equals-mixes-fields",
        [
            "class C { int a; int b; public boolean equals(Object o) { C c = (C) o; return a == c.a && b == c.b; } }",
        ]),

        ("java/hash-of-uncompared-field",
        [
            "class C { int a; int b; public boolean equals(Object o) { C c = (C) o; return a == c.a && b == c.b; } public int hashCode() { return a; } }",
        ]),

        ("java/duplicate-data-provider",
        [
            """class C { @DataProvider(name = "a") Object[][] f() { return x; } @DataProvider(name = "b") Object[][] g() { return y; } }""",
        ]),

        ("java/duration-get-unit",
        [
            "import java.time.Duration; import java.time.temporal.ChronoUnit; class C { long f(Duration a) { return a.toMinutes() + a.get(ChronoUnit.SECONDS); } }",
        ]),

        ("java/not-a-comparator",
        [
            "class C { void f(Stream<Integer> a) { a.sorted(Integer::compare); a.reduce(Math::max); } }",
        ]),

        ("java/constant-instance-field",
        [
            "class C { private static final int MAX = 3; private final int a = f(); }",
        ]),

        ("java/enumeration-implemented",
        [
            "import java.util.Iterator; class C implements Iterator<String> { }",
        ]),

        ("java/missing-javadoc",
        [
            "/** A thing. */\npublic class C { /** Does it. */ public void f() { } @Override public String toString() { return a; } void g() { } }",
        ]),

        ("java/member-order",
        [
            "class C { int a; C() { } void f() { } }",
        ]),

        ("java/default-package",
        [
            "package a; public class C { }",
        ]),

        ("java/field-as-local",
        [
            "class C { private int a; private int b; int f() { a = 3; return a + 1; } int g() { return a; } int h() { b++; return b; } }",
        ]),

        ("java/abstract-class-as-interface",
        [
            "abstract class C { public abstract void f(); public void g() { } }",
        ]),

        ("java/field-named-like-class",
        [
            "class Address { String street; } class Node { Node node; }",
        ]),

        ("java/package-private-field",
        [
            "class C { private int a; @Inject B b; static final int D = 3; }",
        ]),

        ("java/useless-transient",
        [
            "class C implements java.io.Serializable { private transient int a; }",
        ]),

        ("java/result-set-is-last",
        [
            "import java.sql.ResultSet; class C { void f(ResultSet a) throws Exception { while (a.next()) { b(); } } }",
        ]),

        ("java/control-character-in-literal",
        [
            """class C { String a = "b\tc"; }""",
        ]),

        ("java/long-inner-class",
        [
            "class C { class D { int a; } }",
        ]),

        ("java/unextendable-class-not-final",
        [
            "final class C { private C() { } static C of() { return new C(); } }",
        ]),

        ("java/too-many-static-imports",
        [
            "import static a.B.c; import a.D; class C { }",
        ]),

        ("java/test-class-naming",
        [
            "class OrdersTest { @Test void f() { assertTrue(a()); } }",
        ]),

        ("java/test-method-naming",
        [
            "class CTest { @Test void findsIt() { assertTrue(a()); } }",
        ]),

        ("java/private-request-mapping",
        [
            """class C { @GetMapping("/a") public String f() { return a; } private String g() { return a; } }""",
        ]),

        ("java/boxed-functional-interface",
        [
            "class C { void f(Predicate<String> a, Function<String, String> b) { } }",
        ]),

        ("java/byte-by-byte-stream",
        [
            "import java.io.OutputStream; class C extends OutputStream { public void write(int b) { a.add(b); } public void write(byte[] b, int c, int d) { a.add(b, c, d); } }",
        ]),

        ("java/equals-parameter-not-null",
        [
            "class C { public boolean equals(@Nullable Object o) { return o == this; } }",
        ]),

        ("java/constructor-takes-key",
        [
            "class C { Map<Integer, List<String>> a; void f(int b) { a.computeIfAbsent(b, k -> new ArrayList<>()).add(c); } }",
        ]),

        ("java/boxed-boolean-condition",
        [
            "class C { void f(Boolean a, boolean c) { if (Boolean.TRUE.equals(a)) { b(); } if (c) { b(); } } }",
        ]),

        ("java/needless-text-block",
        [
            "class C { String a = \"\"\"\n  b\n  c \"d\"\n  \"\"\" ; String e = \"f\"; }",
        ]),

        ("java/junit4-test",
        [
            "import org.junit.jupiter.api.Test; class CTest { @Test void f() { assertTrue(a()); } }",
        ]),

        ("java/assertions-to-chain",
        [
            "class CTest { @Test void f() { assertThat(a).isNotNull().hasSize(1); assertThat(b).isNull(); } }",
        ]),

        ("java/thrown-by-alone",
        [
            "class CTest { @Test void f() { assertThatThrownBy(() -> a()).isInstanceOf(B.class); } }",
        ]),

        ("java/concatenated-lines",
        [
            """class C { String a = "b" + "c"; String e = "b\n" + f; }""",
        ]),

        ("java/needless-switch-block",
        [
            "class C { int f(int a) { return switch (a) { case 1 -> 2; default -> { g(); yield 3; } }; } }",
        ]),

        ("java/class-as-record",
        [
            "final class P { private int a; P(int a) { this.a = a; } int getA() { return a; } } record Q(int a) { }",
        ]),

        ("java/stacked-case-labels",
        [
            "class C { void f(int a) { switch (a) { case 1, 2: b(); break; default: c(); } } }",
        ]),

        ("java/repeated-type",
        [
            "class C { void f() { var a = new Order(); Shape b = new Circle(); } }",
        ]),

        ("java/redundant-permits",
        [
            "sealed interface A { } record B() implements A { } sealed interface D permits E { }",
        ]),

        ("java/collection-sized-by-elements",
        [
            "import java.util.*; class C { void f(List<String> a) { Map<String, String> b = HashMap.newHashMap(a.size()); List<String> c = new ArrayList<>(a.size()); } }",
        ]),

        ("java/bean-naming",
        [
            """@Component("myBean") class C { }""",
        ]),

        ("java/dirties-context-mode",
        [
            "@DirtiesContext(classMode = ClassMode.AFTER_CLASS) class CTest { }",
        ]),

        ("java/comment-with-extra-slashes",
        [
            "class C { void f() { // Adds one\n a(); } }",
        ]),

        ("java/scoped-value-dropped",
        [
            "class C { void f() { ScopedValue.where(A, b).run(() -> g()); } }",
        ]),

        ("java/dangling-javadoc",
        [
            "class C { /** Adds one */ void f() { /* now */ a(); } }",
        ]),

        ("java/now-without-zone",
        [
            "import java.time.LocalDate; class C { Object a = LocalDate.now(clock); }",
        ]),

        ("java/month-as-number",
        [
            "import java.time.*; class C { Object a = LocalDate.of(2026, Month.MARCH, 4); }",
        ]),

        ("java/roundabout-now",
        [
            "import java.util.Date; class C { Object a = new Date(); Object b = new Date(System.currentTimeMillis() + 5); }",
        ]),

        ("java/mock-in-then-return",
        [
            "class CTest { void f() { B c = mock(B.class); when(a.b()).thenReturn(c); } }",
        ]),

        ("java/octal-escape-before-digit",
        [
            """class C { String a = "\12"; String b = "\0"; }""",
        ]),

        ("java/static-lock-for-instance",
        [
            "class C { private final Object gate = new Object(); private static int b; private int a; void f() { synchronized (gate) { a++; } } }",
        ]),

        ("java/magic-number",
        [
            "class C { static final int LIMIT = 37; int f(int a) { return a * LIMIT + 1; } }",
        ]),

        ("java/hardcoded-uri",
        [
            """class C { String a = "/v1/users"; String b = "http://www.w3.org/2001/XMLSchema"; }""",
        ]),
    ];
}
