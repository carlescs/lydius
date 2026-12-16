using Lydius.Analyzers.Java;
using Lydius.Core.Findings;

namespace Lydius.Rules.Java.Tests;

/// <summary>
/// Each rule on small Java snippets, wrapped in a class with the imports they need. Credential-shaped snippets contain
/// <c>@@</c>, removed before analysis, so neither the secrets analyzer nor the C# rules flag this file when Lydius scans
/// its own repository.
/// </summary>
public sealed class RuleTests
{
    public static TheoryData<string, string> Positives => Cases(
        ("java/sql-injection",
        [
            "void f(Connection c, String id) throws Exception { c.createStatement().executeQuery(\"SELECT * FROM users WHERE id = \" + id); }",
            "void f(Statement st, String name) throws Exception { String sql = \"DELETE FROM t WHERE name = '\" + name + \"'\"; st.executeUpdate(sql); }",
            "void f(Connection c, String col) throws Exception { c.prepareStatement(String.format(\"SELECT id FROM t ORDER BY %s\", col)); }",
            "void f(EntityManager em, String n) { em.createQuery(\"from User u where u.name = '\" + n + \"'\"); }",
            "void f(JdbcTemplate jdbc, String id) { jdbc.queryForList(\"SELECT * FROM orders WHERE customer = \" + id); }",
            "void f(Statement st, String t) throws Exception { StringBuilder sb = new StringBuilder(\"SELECT * FROM \"); sb.append(t); st.execute(sb.toString()); }",
            "void f(Statement st, String w) throws Exception { String sql = \"SELECT * FROM t\"; sql += \" WHERE a = \" + w; st.executeQuery(sql); }",
            "void f(Session s, String n) { s.createNativeQuery(\"SELECT * FROM t WHERE n = '%s'\".formatted(n)); }",
        ]),

        ("java/command-injection",
        [
            "void f(String host) throws Exception { Runtime.getRuntime().exec(\"ping -c 1 \" + host); }",
            "void f(String file) throws Exception { Runtime.getRuntime().exec(new String[] { \"sh\", \"-c\", \"cat \" + file }); }",
            "void f(String dir) throws Exception { new ProcessBuilder(\"bash\", \"-c\", \"ls \" + dir).start(); }",
            "void f(String b) throws Exception { String cmd = \"git checkout \" + b; Runtime rt = Runtime.getRuntime(); rt.exec(cmd); }",
            "void f(String d) throws Exception { ProcessBuilder pb = new ProcessBuilder(); pb.command(\"cmd.exe\", \"/c\", d); }",
            "void f(String s) throws Exception { new ProcessBuilder(List.of(\"/bin/sh\", \"-c\", s)).start(); }",
        ]),

        ("java/weak-hash",
        [
            "byte[] f(byte[] d) throws Exception { return MessageDigest.getInstance(\"MD5\").digest(d); }",
            "byte[] f(byte[] d) throws Exception { return java.security.MessageDigest.getInstance(\"SHA-1\").digest(d); }",
            "String f(String s) { return DigestUtils.md5Hex(s); }",
            "String f(String s) { return md5Hex(s); }",
            "HashCode f(byte[] b) { return Hashing.sha1().hashBytes(b); }",
        ]),

        ("java/weak-cipher",
        [
            "Cipher f() throws Exception { return Cipher.getInstance(\"DES/CBC/PKCS5Padding\"); }",
            "Cipher f() throws Exception { return Cipher.getInstance(\"RC4\"); }",
            "Cipher f() throws Exception { return Cipher.getInstance(\"DESede/CBC/PKCS5Padding\"); }",
            "Cipher f() throws Exception { return Cipher.getInstance(\"AES/ECB/PKCS5Padding\"); }",
            "Cipher f() throws Exception { return Cipher.getInstance(\"AES\"); }",
        ]),

        ("java/insecure-random",
        [
            "String f() { String token = Long.toHexString(new Random().nextLong()); return token; }",
            "String generateResetToken() { return String.valueOf(ThreadLocalRandom.current().nextInt(100000, 999999)); }",
            "private final Random random = new Random(); String createSessionId() { return Integer.toString(random.nextInt()); }",
            "void f(User u) { u.setPassword(RandomStringUtils.randomAlphanumeric(12)); }",
            "void f() { double salt = Math.random(); }",
        ]),

        ("java/unsafe-deserialization",
        [
            "Object f(InputStream in) throws Exception { ObjectInputStream ois = new ObjectInputStream(in); return ois.readObject(); }",
            "Object f(InputStream in) throws Exception { return new ObjectInputStream(in).readObject(); }",
            "Object f(InputStream in) { return new XMLDecoder(in).readObject(); }",
            "Object f(String xml) { XStream x = new XStream(); return x.fromXML(xml); }",
            "void f() { ObjectMapper m = new ObjectMapper(); m.enableDefaultTyping(); }",
            "Object f(String s) { Yaml yaml = new Yaml(); return yaml.load(s); }",
        ]),

        ("java/xxe",
        [
            "Document f(InputStream in) throws Exception { return DocumentBuilderFactory.newInstance().newDocumentBuilder().parse(in); }",
            "void f(InputStream in, DefaultHandler h) throws Exception { SAXParserFactory.newInstance().newSAXParser().parse(in, h); }",
            "XMLStreamReader f(InputStream in) throws Exception { XMLInputFactory f = XMLInputFactory.newFactory(); return f.createXMLStreamReader(in); }",
            "Transformer f() throws Exception { return TransformerFactory.newInstance().newTransformer(); }",
            "Document f(File file) throws Exception { return new SAXReader().read(file); }",
        ]),

        ("java/tls-validation-disabled",
        [
            "TrustManager[] f() { return new TrustManager[] { new X509TrustManager() { public void checkClientTrusted(X509Certificate[] c, String a) { } public void checkServerTrusted(X509Certificate[] c, String a) { } public X509Certificate[] getAcceptedIssuers() { return new X509Certificate[0]; } } }; }",
            "class V implements HostnameVerifier { public boolean verify(String host, SSLSession session) { return true; } }",
            "void f() { HttpsURLConnection.setDefaultHostnameVerifier((host, session) -> true); }",
            "HostnameVerifier v = (h, s) -> { return true; };",
            "void f(HttpClientBuilder b) { b.setSSLHostnameVerifier(NoopHostnameVerifier.INSTANCE); }",
            "void f(HttpClientBuilder b) { b.setSSLHostnameVerifier(new NoopHostnameVerifier()); }",
            "SslContext f() throws Exception { return SslContextBuilder.forClient().trustManager(InsecureTrustManagerFactory.INSTANCE).build(); }",
        ]),

        ("java/hardcoded-credential",
        [
            "private String dbPass@@word = \"hunter2-Prod\";",
            "private static final String API_TOKEN =@@ \"tok3n-98765432\";",
            "void f(DataSource ds) { ds.setPassword(@@\"Summer2024!\"); }",
            "void f() throws Exception { DriverManager.getConnection(\"jdbc:postgresql://db/app\", \"app\", @@\"Winter2025\"); }",
            "void f(Config c) { c.clientSecret =@@ \"s3cr3t-value-42\"; }",
            "String conn = \"Server=db.prod;Database=x;User Id=app;Pass@@word=Winter2025;\";",
        ]),

        ("java/path-traversal",
        [
            "void f(HttpServletRequest req) throws Exception { new FileInputStream(\"/data/\" + req.getParameter(\"file\")); }",
            "byte[] f(@RequestParam String name) throws Exception { return Files.readAllBytes(Paths.get(\"/uploads\", name)); }",
            "File baseDir; void f(@PathVariable(\"id\") String id) { File file = new File(baseDir, id); file.delete(); }",
            "Path uploads; @GetMapping(\"/download\") FileSystemResource f(String path) { return new FileSystemResource(uploads.resolve(path)); }",
            "void f(@QueryParam(\"p\") String p) throws Exception { Path target = Path.of(\"/var/data\").resolve(p); Files.writeString(target, \"x\"); }",
            "void f(HttpServletRequest request) throws Exception { String name = request.getHeader(\"X-File\").trim(); new FileWriter(name); }",
        ]),

        ("java/ssrf",
        [
            "byte[] f(@RequestParam String url) throws Exception { return new URL(url).openStream().readAllBytes(); }",
            "String f(@RequestParam String target, RestTemplate rest) { return rest.getForObject(target, String.class); }",
            "void f(HttpServletRequest req) throws Exception { URLConnection c = new URL(\"http://\" + req.getParameter(\"host\") + \"/status\").openConnection(); }",
            "private final WebClient webClient = WebClient.create(); Object f(@RequestParam String callback) { return webClient.post().uri(callback).retrieve(); }",
            "void f(@RequestParam String u, CloseableHttpClient client) throws Exception { client.execute(new HttpGet(u)); }",
            "HttpRequest f(@QueryParam(\"endpoint\") String endpoint) { return HttpRequest.newBuilder(URI.create(endpoint)).build(); }",
            "Request f(@RequestParam String hook) { return new Request.Builder().url(hook).build(); }",
            "Document f(@RequestParam String page) throws Exception { return Jsoup.connect(page).get(); }",
        ]),

        ("java/empty-catch",
        [
            "void f() { try { run(); } catch (Exception e) { } }",
            "void f() { try { run(); } catch (IOException | RuntimeException e) {} }",
            "void f() { try (var in = open()) { read(in); } catch (Exception ex) { } finally { done(); } }",
        ]));

    public static TheoryData<string, string> NearMisses => Cases(
        ("java/sql-injection",
        [
            "void f(Connection c, String id) throws Exception { PreparedStatement ps = c.prepareStatement(\"SELECT * FROM users WHERE id = ?\"); ps.setString(1, id); }",
            "void f(Statement st) throws Exception { st.executeQuery(\"SELECT * FROM users WHERE id = \" + MAX_ID); }",
            "void f(Executor e, String task) { e.execute(\"run \" + task); }",
            "void f(EntityManager em, String n) { em.createQuery(\"from User u where u.name = :n\").setParameter(\"n\", n); }",
            "void f(Repository r, String id) { r.update(\"status-\" + id); }",
        ]),

        ("java/command-injection",
        [
            "void f(String branch) throws Exception { new ProcessBuilder(\"git\", \"checkout\", branch).start(); }",
            "void f() throws Exception { Runtime.getRuntime().exec(\"ls -la\"); }",
            "void f() throws Exception { new ProcessBuilder(\"sh\", \"-c\", \"ls -la\").start(); }",
            "void f(Executor e, String s) { e.exec(\"ls \" + s); }",
            "void f(String file) throws Exception { Runtime.getRuntime().exec(new String[] { \"cat\", file }); }",
        ]),

        ("java/weak-hash",
        [
            "byte[] f(byte[] d) throws Exception { return MessageDigest.getInstance(\"SHA-256\").digest(d); }",
            "String f(String s) { return DigestUtils.sha256Hex(s); }",
            "byte[] f(String alg) throws Exception { return MessageDigest.getInstance(alg).digest(); }",
            "Object f(MyHashes h) { return h.md5(); }",
        ]),

        ("java/weak-cipher",
        [
            "Cipher f() throws Exception { return Cipher.getInstance(\"AES/GCM/NoPadding\"); }",
            "Cipher f() throws Exception { return Cipher.getInstance(\"ChaCha20-Poly1305\"); }",
            "Cipher f() throws Exception { return Cipher.getInstance(\"RSA/ECB/OAEPWithSHA-256AndMGF1Padding\".replace(\"x\", \"y\")); }",
            "Object f(Registry r) { return r.getInstance(\"DES\"); }",
        ]),

        ("java/insecure-random",
        [
            "int f(List<String> items) { return new Random().nextInt(items.size()); }",
            "String generateToken() { byte[] b = new byte[32]; new SecureRandom().nextBytes(b); return Base64.getEncoder().encodeToString(b); }",
            "long backoff() { return (long) (Math.random() * 1000); }",
            "void shuffle(List<String> l) { Collections.shuffle(l, new Random(42)); }",
            "private final Random source = new SecureRandom(); String generateNonce() { byte[] b = new byte[16]; source.nextBytes(b); return HexFormat.of().formatHex(b); }",
        ]),

        ("java/unsafe-deserialization",
        [
            "Object f(InputStream in) throws Exception { ObjectInputStream ois = new ObjectInputStream(in); ois.setObjectInputFilter(FILTER); return ois.readObject(); }",
            "Object f(String xml) { XStream x = new XStream(); x.allowTypes(new Class[] { Order.class }); return x.fromXML(xml); }",
            "Object f(String s) { Yaml yaml = new Yaml(new SafeConstructor(new LoaderOptions())); return yaml.load(s); }",
            "Object f(Reader r) throws Exception { return r.readObject(); }",
            "private void readObject(ObjectInputStream stream) throws IOException, ClassNotFoundException { stream.defaultReadObject(); items = (List<String>) stream.readObject(); }",
            "Order f(ObjectMapper m, String json) throws Exception { return m.readValue(json, Order.class); }",
        ]),

        ("java/xxe",
        [
            "Document f(InputStream in) throws Exception { DocumentBuilderFactory dbf = DocumentBuilderFactory.newInstance(); dbf.setFeature(\"http://apache.org/xml/features/disallow-doctype-decl\", true); return dbf.newDocumentBuilder().parse(in); }",
            "XMLStreamReader f(InputStream in) throws Exception { XMLInputFactory f = XMLInputFactory.newFactory(); f.setProperty(XMLInputFactory.SUPPORT_DTD, false); return f.createXMLStreamReader(in); }",
            "Transformer f() throws Exception { TransformerFactory t = TransformerFactory.newInstance(); t.setAttribute(XMLConstants.ACCESS_EXTERNAL_DTD, \"\"); return t.newTransformer(); }",
            "Object f(MyFactory m) { return m.newInstance(); }",
            "static DocumentBuilderFactory factory; static { factory = DocumentBuilderFactory.newInstance(); } Document parse(InputStream in) throws Exception { DocumentBuilder b = factory.newDocumentBuilder(); b.setEntityResolver(RESOLVER); return b.parse(in); }",
            "void f(SAXParserFactory spf) throws Exception { spf.setFeature(DISALLOW_DOCTYPE, true); } static final String DISALLOW_DOCTYPE = \"http://apache.org/xml/features/disallow-doctype-decl\"; void g() throws Exception { SAXParserFactory spf = SAXParserFactory.newInstance(); spf.setFeature(DISALLOW_DOCTYPE, true); }",
        ]),

        ("java/tls-validation-disabled",
        [
            "class T implements X509TrustManager { public void checkServerTrusted(X509Certificate[] c, String a) throws CertificateException { delegate.checkServerTrusted(c, a); } }",
            "class V implements HostnameVerifier { public boolean verify(String host, SSLSession session) { return ALLOWED.contains(host); } }",
            "void f() { HttpsURLConnection.setDefaultHostnameVerifier((host, session) -> host.endsWith(\".example.com\")); }",
            "boolean verify(String user, String password) { return true; }",
            "void f(List<String> l) { l.removeIf((a) -> true); }",
            "void f(HttpClientBuilder b) { b.setSSLHostnameVerifier(new DefaultHostnameVerifier()); }",
        ]),

        ("java/hardcoded-credential",
        [
            "private String password = System.getenv(\"DB_PASSWORD\");",
            "private static final String PASSWORD_PARAM = \"password\";",
            "void f(DataSource ds, String pw) { ds.setPassword(pw); }",
            "void f(Form form) { form.setTitle(\"Change your password\"); }",
            "void f(String pw) throws Exception { DriverManager.getConnection(\"jdbc:postgresql://db/app\", \"app\", pw); }",
            "String conn = \"Server=db.prod;Database=x;Integrated Security=true;\";",
            "public static final String JPA_JDBC_PASSWORD = \"javax.persistence.jdbc.password\";",
            "static final String HEADER_ALLOW_CREDENTIALS = \"Access-Control-Allow-Credentials\";",
        ]),

        ("java/path-traversal",
        [
            "void f(HttpServletRequest req) throws Exception { new FileInputStream(\"/data/\" + FilenameUtils.getName(req.getParameter(\"file\"))); }",
            "Path base; byte[] f(@RequestParam String name) throws Exception { Path p = base.resolve(name).normalize(); if (!p.startsWith(base)) throw new SecurityException(); return Files.readAllBytes(p); }",
            "byte[] f(String name) throws Exception { return Files.readAllBytes(Paths.get(\"/uploads\", name)); }",
            "File dir; void f(@RequestParam String name) throws Exception { if (name.contains(\"..\")) throw new IllegalArgumentException(); new FileInputStream(new File(dir, name)); }",
            "byte[] f(@RequestParam String name) throws Exception { return Files.readAllBytes(Paths.get(\"/uploads\").resolve(Paths.get(name).getFileName())); }",
            "void f(@RequestHeader String token) throws Exception { cache.get(token); new FileInputStream(CONFIG_PATH); }",
        ]),

        ("java/ssrf",
        [
            "String f(@RequestParam String id, RestTemplate rest) { return rest.getForObject(\"https://api.example.com/users/\" + id, String.class); }",
            "private final WebClient webClient = WebClient.create(); Object f(@RequestParam String id) { return webClient.get().uri(\"/users/{id}\", id).retrieve(); }",
            "String f(@RequestParam String url, RestTemplate rest) { if (!ALLOWED.contains(URI.create(url).getHost())) throw new IllegalArgumentException(); return rest.getForObject(url, String.class); }",
            "String f(String url, RestTemplate rest) { return rest.getForObject(url, String.class); }",
            "String f(@RequestParam String q, RestTemplate rest) { return rest.getForObject(String.format(\"https://search.example.com/api?q=%s\", q), String.class); }",
            "void f(@RequestParam String name) throws Exception { new URL(CONFIG_URL).openStream(); }",
        ]),

        ("java/empty-catch",
        [
            "void f() { try { run(); } catch (Exception e) { log.warn(\"run failed\", e); } }",
            "void f() { try { run(); } catch (InterruptedException e) { // shutting down, nothing to do\n } }",
            "void f() { try { Integer.parseInt(s); } catch (NumberFormatException ignored) { } }",
            "void f() { try { run(); } catch (Exception e) { throw new IllegalStateException(e); } }",
        ]));

    [Theory]
    [MemberData(nameof(Positives))]
    public void Finds(string ruleId, string code) => Assert.Contains(ruleId, Analyze(code).Select(f => f.RuleId));

    [Theory]
    [MemberData(nameof(NearMisses))]
    public void Ignores(string ruleId, string code) => Assert.DoesNotContain(ruleId, Analyze(code).Select(f => f.RuleId));

    [Fact]
    public void Every_rule_has_positive_and_negative_cases()
    {
        var rules = TestRules.All.Select(r => r.Id).ToHashSet();

        Assert.Equal(rules, Positives.Select(row => row.Data.Item1).ToHashSet());
        Assert.Equal(rules, NearMisses.Select(row => row.Data.Item1).ToHashSet());
    }

    [Theory]
    [InlineData("Cipher f() throws Exception { return Cipher.getInstance(\"DES\"); }", Severity.High)]
    [InlineData("Cipher f() throws Exception { return Cipher.getInstance(\"DESede\"); }", Severity.Medium)]
    [InlineData("Cipher f() throws Exception { return Cipher.getInstance(\"AES/ECB/NoPadding\"); }", Severity.Medium)]
    public void Broken_ciphers_are_high_and_weak_ones_medium(string code, Severity severity) =>
        Assert.Equal(severity, Assert.Single(Analyze(code)).Severity);

    [Fact]
    public void A_local_connection_string_is_low()
    {
        var finding = Assert.Single(Analyze("String conn = \"Server=localhost;Database=x;Pass@@word=Winter2025;\";"));

        Assert.Equal(Severity.Low, finding.Severity);
    }

    [Fact]
    public void A_type_of_another_package_with_the_same_name_is_not_reported()
    {
        const string code = "import com.example.crypto.MessageDigest;\nclass A { Object f() { return MessageDigest.getInstance(\"MD5\"); } }";

        Assert.Empty(new JavaAnalyzer(TestRules.All).Analyze("A.java", code, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Findings_name_their_class_and_method_in_the_fingerprint_not_the_line()
    {
        var first = Assert.Single(Analyze("byte[] f() throws Exception { return MessageDigest.getInstance(\"MD5\").digest(); }"));
        var moved = Assert.Single(Analyze("\n\n\nbyte[] f() throws Exception { return MessageDigest.getInstance(\"MD5\").digest(); }"));

        Assert.Equal(first.Fingerprint, moved.Fingerprint);
        Assert.NotEqual(first.Location.StartLine, moved.Location.StartLine);
    }

    /// <summary>One row per code snippet, for each rule.</summary>
    private static TheoryData<string, string> Cases(params (string Rule, string[] Snippets)[] rules)
    {
        var data = new TheoryData<string, string>();
        foreach (var (rule, snippets) in rules)
        {
            foreach (var snippet in snippets)
            {
                data.Add(rule, snippet);
            }
        }

        return data;
    }

    /// <summary>The snippet as the members of a class, or as a whole class when it declares one, after the usual imports.</summary>
    internal static List<Finding> Analyze(string code)
    {
        code = code.Replace("@@", string.Empty, StringComparison.Ordinal);
        var body = code.StartsWith("class ", StringComparison.Ordinal) ? code : $"class Sample {{\n{code}\n}}";
        var source = Imports + body;
        return new JavaAnalyzer(TestRules.All).Analyze("src/main/java/Sample.java", source, TestContext.Current.CancellationToken);
    }

    private const string Imports = """
        import java.io.*;
        import java.sql.*;
        import java.util.*;
        import java.util.concurrent.ThreadLocalRandom;
        import java.net.*;
        import java.net.http.HttpRequest;
        import java.nio.file.*;
        import javax.servlet.http.HttpServletRequest;
        import javax.ws.rs.QueryParam;
        import okhttp3.Request;
        import org.apache.commons.io.FilenameUtils;
        import org.apache.http.client.methods.HttpGet;
        import org.apache.http.impl.client.CloseableHttpClient;
        import org.jsoup.Jsoup;
        import org.jsoup.nodes.Document;
        import org.springframework.core.io.FileSystemResource;
        import org.springframework.web.bind.annotation.*;
        import org.springframework.web.client.RestTemplate;
        import org.springframework.web.reactive.function.client.WebClient;
        import java.security.MessageDigest;
        import java.security.SecureRandom;
        import java.security.cert.X509Certificate;
        import java.beans.XMLDecoder;
        import javax.crypto.Cipher;
        import javax.net.ssl.*;
        import javax.xml.XMLConstants;
        import javax.xml.parsers.*;
        import javax.xml.stream.*;
        import javax.xml.transform.*;
        import javax.persistence.EntityManager;
        import org.apache.commons.codec.digest.DigestUtils;
        import org.apache.commons.lang3.RandomStringUtils;
        import org.apache.http.conn.ssl.NoopHostnameVerifier;
        import org.dom4j.io.SAXReader;
        import org.springframework.jdbc.core.JdbcTemplate;
        import org.yaml.snakeyaml.Yaml;
        import com.fasterxml.jackson.databind.ObjectMapper;
        import com.google.common.hash.Hashing;
        import com.thoughtworks.xstream.XStream;
        import io.netty.handler.ssl.util.InsecureTrustManagerFactory;
        import static org.apache.commons.codec.digest.DigestUtils.md5Hex;

        """;
}
