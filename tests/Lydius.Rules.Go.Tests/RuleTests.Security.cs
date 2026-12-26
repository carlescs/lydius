namespace Lydius.Rules.Go.Tests;

/// <summary>Cases for the security rules.</summary>
public sealed partial class RuleTests
{
    private static readonly (string Rule, string[] Reported, string[] Ignored)[] SecurityCases =
    [
        ("go/sql-injection",
        [
            "func f(db *sql.DB, id string) { db.Query(\"SELECT * FROM users WHERE id = \" + id) }",
            "func f(ctx context.Context, db *sql.DB, name string) { q := fmt.Sprintf(\"DELETE FROM t WHERE name = '%s'\", name); db.ExecContext(ctx, q) }",
            "func f(db *sql.DB, w string) { q := \"SELECT a FROM t\"; q += \" WHERE \" + w; db.QueryRow(q) }",
            "func f(tx *sql.Tx, t string) { tx.Prepare(\"INSERT INTO \" + t + \" VALUES (?)\") }",
        ],
        [
            "func f(db *sql.DB, id string) { db.Query(\"SELECT * FROM users WHERE id = $1\", id) }",
            "const table = \"users\"\nfunc f(db *sql.DB) { db.Query(\"SELECT * FROM \" + table) }",
            "func f(db *sql.DB, n int) { db.Query(fmt.Sprintf(\"SELECT * FROM t LIMIT %d\", n)) }",
            "func f(db *sql.DB, id string) { db.Query(\"SELECT * FROM t WHERE \" + \"a = ?\", id) }",
            "func f(c *cache, id string) { c.Get(\"user:\" + id) }",
        ]),

        ("go/command-injection",
        [
            "func f(host string) { exec.Command(\"sh\", \"-c\", \"ping \" + host).Run() }",
            "func f(ctx context.Context, d string) { cmd := fmt.Sprintf(\"ls %s\", d); exec.CommandContext(ctx, \"/bin/bash\", \"-c\", cmd) }",
            "func h(w http.ResponseWriter, r *http.Request) { exec.Command(r.FormValue(\"tool\")) }",
            "func h(w http.ResponseWriter, r *http.Request) { exec.Command(\"bash\", \"-c\", r.FormValue(\"c\")) }",
        ],
        [
            "func f(host string) { exec.Command(\"ping\", \"-c\", \"1\", host).Run() }",
            "{ exec.Command(\"sh\", \"-c\", \"ls | wc -l\").Run() }",
            "func h(w http.ResponseWriter, r *http.Request) { tool := r.FormValue(\"tool\"); if !isAllowed(tool) { return }; exec.Command(tool) }",
        ]),

        ("go/argument-injection",
        [
            "func h(w http.ResponseWriter, r *http.Request) { exec.Command(\"git\", \"log\", r.FormValue(\"branch\")) }",
            "func h(c *gin.Context) { b := c.Query(\"b\"); exec.Command(\"tar\", b) }",
        ],
        [
            "func h(w http.ResponseWriter, r *http.Request) { exec.Command(\"git\", \"log\", \"--\", r.FormValue(\"branch\")) }",
            "func h(w http.ResponseWriter, r *http.Request) { exec.Command(\"git\", \"--branch=\" + r.FormValue(\"b\")) }",
            "func f(b string) { exec.Command(\"git\", b) }",
        ]),

        ("go/path-traversal",
        [
            "func h(w http.ResponseWriter, r *http.Request) { os.ReadFile(filepath.Join(\"data\", r.URL.Query().Get(\"f\"))) }",
            "func h(w http.ResponseWriter, r *http.Request) { name := r.PathValue(\"name\"); f, err := os.Open(\"files/\" + name); use(f, err) }",
            "func h(w http.ResponseWriter, r *http.Request) { var in input; json.NewDecoder(r.Body).Decode(&in); os.Remove(in.Path) }",
            "func h(w http.ResponseWriter, r *http.Request) { os.Stat(r.FormValue(\"f\")) }",
        ],
        [
            "func h(w http.ResponseWriter, r *http.Request) { os.ReadFile(filepath.Join(\"data\", filepath.Base(r.FormValue(\"f\")))) }",
            "func h(w http.ResponseWriter, r *http.Request) { name := r.FormValue(\"f\"); if !filepath.IsLocal(name) { return }; os.Open(name) }",
            "func f(name string) { os.Open(name) }",
            "func h(w http.ResponseWriter, r *http.Request) { id, _ := strconv.Atoi(r.FormValue(\"id\")); os.Open(fmt.Sprintf(\"%d.txt\", id)) }",
            "func h(w http.ResponseWriter, r *http.Request) { os.Open(files[r.FormValue(\"f\")]) }",
        ]),

        ("go/xpath-injection",
        [
            "func f(doc *xmlquery.Node, name string) { xmlquery.Find(doc, \"//user[@name='\" + name + \"']\") }",
            "func h(w http.ResponseWriter, r *http.Request) { xmlquery.FindOne(doc, r.FormValue(\"q\")) }",
        ],
        [
            "func f(doc *xmlquery.Node) { xmlquery.Find(doc, \"//user\") }",
        ]),

        ("go/unsafe-deserialization",
        [
            "func h(w http.ResponseWriter, r *http.Request) { gob.NewDecoder(r.Body).Decode(&v) }",
        ],
        [
            "func h(w http.ResponseWriter, r *http.Request) { json.NewDecoder(r.Body).Decode(&v) }",
            "func f(in io.Reader) { gob.NewDecoder(in).Decode(&v) }",
        ]),

        ("go/server-side-request-forgery",
        [
            "func h(w http.ResponseWriter, r *http.Request) { http.Get(r.FormValue(\"url\")) }",
            "func h(w http.ResponseWriter, r *http.Request) { u := \"http://\" + r.FormValue(\"host\") + \"/x\"; req, _ := http.NewRequest(\"GET\", u, nil); use(req) }",
            "func h(c *http.Client, r *http.Request) { c.Get(r.URL.Query().Get(\"u\")) }",
        ],
        [
            "func h(w http.ResponseWriter, r *http.Request) { http.Get(\"https://api.example.com/users/\" + r.FormValue(\"id\")) }",
            "func f(u string) { http.Get(u) }",
            "func h(w http.ResponseWriter, r *http.Request) { u := r.FormValue(\"url\"); if !allowedHost(u) { return }; http.Get(u) }",
        ]),

        ("go/log-injection",
        [
            "func h(w http.ResponseWriter, r *http.Request) { log.Printf(\"user %s\", r.FormValue(\"user\")) }",
            "func h(w http.ResponseWriter, r *http.Request) { log.Println(\"agent\", r.UserAgent()) }",
        ],
        [
            "func h(w http.ResponseWriter, r *http.Request) { log.Printf(\"user %q\", r.FormValue(\"user\")) }",
            "func f(u string) { log.Println(u) }",
        ]),

        ("go/open-redirect",
        [
            "func h(w http.ResponseWriter, r *http.Request) { http.Redirect(w, r, r.FormValue(\"next\"), 302) }",
            "func h(c *gin.Context) { c.Redirect(302, c.Query(\"next\")) }",
            "func h(w http.ResponseWriter, r *http.Request) { w.Header().Set(\"Location\", r.URL.Query().Get(\"u\")) }",
        ],
        [
            "func h(w http.ResponseWriter, r *http.Request) { http.Redirect(w, r, \"/users/\" + r.FormValue(\"id\"), 302) }",
            "func h(w http.ResponseWriter, r *http.Request) { http.Redirect(w, r, \"https://\" + r.Host + r.RequestURI, 301) }",
            "func h(w http.ResponseWriter, r *http.Request) { next := r.FormValue(\"next\"); if !strings.HasPrefix(next, \"/app\") { return }; http.Redirect(w, r, next, 302) }",
        ]),

        ("go/zip-slip",
        [
            "func f(z *zip.Reader, dir string) { for _, f := range z.File { p := filepath.Join(dir, f.Name); os.Create(p) } }",
            "func f(t *tar.Reader, dir string) { for { h, err := t.Next(); if err != nil { return }; os.Create(filepath.Join(dir, h.Name)) } }",
        ],
        [
            "func f(z *zip.Reader, dir string) { for _, f := range z.File { if !filepath.IsLocal(f.Name) { continue }; os.Create(filepath.Join(dir, f.Name)) } }",
            "func f(files []file, dir string) { for _, f := range files { os.Create(filepath.Join(dir, f.Name)) } }",
            "func f(t *tar.Reader) { h, _ := t.Next(); use(filepath.Join(\"/\", h.Name)) }",
        ]),

        ("go/reflection-injection",
        [
            "func h(w http.ResponseWriter, r *http.Request) { reflect.ValueOf(s).MethodByName(r.FormValue(\"m\")).Call(nil) }",
        ],
        [
            "func f(name string) { reflect.ValueOf(s).MethodByName(name) }",
            "func h(w http.ResponseWriter, r *http.Request) { m := r.FormValue(\"m\"); if !allowed[m] { return }; reflect.ValueOf(s).MethodByName(m) }",
        ]),

        ("go/environment-from-request",
        [
            "func h(w http.ResponseWriter, r *http.Request) { os.Setenv(\"LANG\", r.FormValue(\"lang\")) }",
            "func h(w http.ResponseWriter, r *http.Request) { cmd := exec.Command(\"tool\"); cmd.Env = append(os.Environ(), \"X=\" + r.FormValue(\"x\")) }",
        ],
        [
            "{ os.Setenv(\"LANG\", \"C\") }",
            "func f(x string) { cmd := exec.Command(\"tool\"); cmd.Env = append(os.Environ(), x) }",
        ]),

        ("go/stack-trace-disclosed",
        [
            "func h(w http.ResponseWriter, r *http.Request) { http.Error(w, string(debug.Stack()), 500) }",
            "func h(w http.ResponseWriter, r *http.Request) { fmt.Fprintf(w, \"%+v\", err) }",
            "func h(w http.ResponseWriter, r *http.Request) { s := debug.Stack(); w.Write(s) }",
        ],
        [
            "func h(w http.ResponseWriter, r *http.Request) { log.Print(string(debug.Stack())); http.Error(w, \"failed\", 500) }",
            "func f(b *bytes.Buffer, err error) { fmt.Fprintf(b, \"%+v\", err) }",
        ]),

        ("go/weak-password-hashing",
        [
            "func f(password string) []byte { h := sha256.Sum256([]byte(password)); return h[:] }",
            "func f(p []byte) { bcrypt.GenerateFromPassword(p, bcrypt.MinCost) }",
            "func f(p, salt []byte) { pbkdf2.Key(p, salt, 1000, 32, sha256.New) }",
            "func f(p []byte) { argon2.IDKey(p, []byte(\"static\"), 1, 64, 4, 32) }",
            "func f(p, salt []byte) { scrypt.Key(p, salt, 1024, 8, 1, 32) }",
        ],
        [
            "func f(data []byte) { sha256.Sum256(data) }",
            "func f(p []byte) { bcrypt.GenerateFromPassword(p, bcrypt.DefaultCost) }",
            "func f(p, salt []byte) { pbkdf2.Key(p, salt, 600000, 32, sha256.New) }",
            "func f(p, salt []byte) { scrypt.Key(p, salt, 1<<15, 8, 1, 32) }",
            "func f(p []byte) { salt := make([]byte, 16); rand.Read(salt); argon2.IDKey(p, salt, 1, 64, 4, 32) }",
        ]),

        ("go/hardcoded-credential",
        [
            "const dbPassword = \"hunter@@22\"",
            "{ password := \"s3cr@@etpw\"; use(password) }",
            "var c = Config{Host: \"x\", Password: \"hunter@@22\"}",
            "{ req.SetBasicAuth(\"admin\", \"adm@@in\") }",
            "func f(t *jwt.Token) { t.SignedString([]byte(\"signing@@words\")) }",
            "var m = map[string]string{\"apiKey\": \"a1b2c3@@d4e5f6\"}",
            "{ sql.Open(\"sqlserver\", \"Server=db;User Id=sa;Pass@@word=hunter22\") }",
        ],
        [
            "var password = os.Getenv(\"DB_PASSWORD\")",
            "const passwordField = \"password\"",
            "const keyPassword = \"db.password\"",
            "func f(t *jwt.Token, key []byte) { t.SignedString(key) }",
            "var c = Config{Password: \"changeme\"}",
            "var r = regexp.MustCompile(\"password=[^ ;]*\")",
            "{ u := url.UserPassword(name, \"xxxxx\"); use(u) }",
            "var m = map[string]string{\"sslpassword\": \"sslpassword\"}",
        ]),

        ("go/insecure-cookie",
        [
            "{ http.SetCookie(w, &http.Cookie{Name: \"s\", Value: v, HttpOnly: true}) }",
            "{ http.SetCookie(w, &http.Cookie{Name: \"s\", Value: v, Secure: true}) }",
            "func h(c *gin.Context) { c.SetCookie(\"a\", v, 3600, \"/\", \"\", false, true) }",
        ],
        [
            "{ http.SetCookie(w, &http.Cookie{Name: \"s\", Value: v, Secure: true, HttpOnly: true}) }",
            "{ http.SetCookie(w, &http.Cookie{Name: \"s\", MaxAge: -1}) }",
            "{ c := &http.Cookie{Name: \"s\"}; c.Secure = true; c.HttpOnly = true }",
            "{ req.AddCookie(&http.Cookie{Name: \"s\", Value: v}) }",
            "func f(secure bool) { x := http.Cookie{Name: \"a\", Secure: secure, HttpOnly: true}; use(x) }",
        ]),

        ("go/insecure-random",
        [
            "{ token := mathrand.Int63(); use(token) }",
            "func newSessionID() int { return mathrand.Intn(1000) }",
            "{ salt[i] = byte(mathrand.Intn(256)) }",
        ],
        [
            "{ delay := mathrand.Intn(100); use(delay) }",
            "{ token := make([]byte, 16); rand.Read(token) }",
        ]),

        ("go/world-accessible-file",
        [
            "{ os.WriteFile(\"a\", b, 0666) }",
            "{ os.MkdirAll(dir, 0o777) }",
            "{ os.Chmod(p, os.FileMode(0777)) }",
        ],
        [
            "{ os.WriteFile(\"a\", b, 0600) }",
            "{ os.MkdirAll(dir, 0755) }",
            "{ os.Chmod(p, mode) }",
        ]),

        ("go/predictable-iv",
        [
            "func f(b cipher.Block) { iv := []byte(\"0123456789abcdef\"); cipher.NewCBCEncrypter(b, iv) }",
            "func f(b cipher.Block) { iv := make([]byte, 16); cipher.NewCTR(b, iv) }",
            "func f(key []byte) { b, _ := aes.NewCipher(key); cipher.NewCBCEncrypter(b, key[:16]) }",
            "func f(g cipher.AEAD, p []byte) { nonce := make([]byte, 12); g.Seal(nil, nonce, p, nil) }",
        ],
        [
            "func f(b cipher.Block) { iv := make([]byte, 16); rand.Read(iv); cipher.NewCBCEncrypter(b, iv) }",
            "func f(b cipher.Block, out []byte) { iv := out[:16]; io.ReadFull(rand.Reader, iv); cipher.NewCTR(b, iv) }",
            "func f(b cipher.Block, iv []byte) { cipher.NewCBCEncrypter(b, iv) }",
            "func f(g cipher.AEAD, p []byte) { nonce := make([]byte, 12); if _, err := io.ReadFull(rand.Reader, nonce); err != nil { return }; g.Seal(nonce, nonce, p, nil) }",
        ]),

        ("go/command-from-path",
        [
            "{ exec.Command(\"git\", \"status\").Run() }",
        ],
        [
            "{ exec.Command(\"/usr/bin/git\", \"status\").Run() }",
            "func f(p string) { exec.Command(p) }",
        ]),

        ("go/weak-tls-protocol",
        [
            "var c = tls.Config{MinVersion: tls.VersionTLS10}",
            "{ c := &tls.Config{}; c.MinVersion = tls.VersionTLS11 }",
            "var c = &tls.Config{MinVersion: tls.VersionTLS10, MaxVersion: tls.VersionTLS12}",
        ],
        [
            "var c = tls.Config{MinVersion: tls.VersionTLS12}",
            "var c = &tls.Config{}",
        ]),

        ("go/weak-crypto-key",
        [
            "{ rsa.GenerateKey(rand.Reader, 1024) }",
            "const bits = 512\nfunc f() { rsa.GenerateKey(rand.Reader, bits) }",
            "{ dsa.GenerateParameters(&p, rand.Reader, dsa.L1024N160) }",
        ],
        [
            "{ rsa.GenerateKey(rand.Reader, 3072) }",
            "func f(n int) { rsa.GenerateKey(rand.Reader, n) }",
        ]),

        ("go/debug-in-production",
        [
            "package main\nimport _ \"net/http/pprof\"",
            "{ gin.SetMode(gin.DebugMode) }",
        ],
        [
            "package main\nimport \"net/http/pprof\"",
            "{ gin.SetMode(gin.ReleaseMode) }",
        ]),

        ("go/weak-hash",
        [
            "{ h := md5.New(); use(h) }",
            "func f(b []byte) { sha1.Sum(b) }",
            "{ hmac.New(sha1.New, key) }",
        ],
        [
            "{ h := sha256.New(); use(h) }",
            "package a\nimport \"example.com/md5\"\nvar h = md5.New()",
            "func f(md5 hasher) { md5.New() }",
        ]),

        ("go/tls-validation-disabled",
        [
            "var c = &tls.Config{InsecureSkipVerify: true}",
            "{ c := &tls.Config{}; c.InsecureSkipVerify = true }",
            "{ x := ssh.InsecureIgnoreHostKey(); use(x) }",
        ],
        [
            "var c = &tls.Config{InsecureSkipVerify: false}",
            "var c = &tls.Config{InsecureSkipVerify: true, VerifyConnection: verify}",
            "func f(skip bool) { c := &tls.Config{InsecureSkipVerify: skip}; use(c) }",
        ]),

        ("go/cleartext-protocol",
        [
            "{ http.Get(\"http://api.acme.com/users\") }",
            "{ http.NewRequest(\"GET\", \"http://api.acme.com/users/\" + id, nil) }",
            "{ grpc.Dial(a, grpc.WithInsecure()) }",
        ],
        [
            "{ http.Get(\"https://api.acme.com/users\") }",
            "{ http.Get(\"http://localhost:8080/users\") }",
            "const ns = \"http://www.w3.org/2000/svg\"",
        ]),

        ("go/public-writable-directory",
        [
            "{ os.ReadFile(\"/tmp/state.json\") }",
        ],
        [
            "{ os.ReadFile(\"/var/lib/app/state.json\") }",
            "{ os.MkdirTemp(\"\", \"app\") }",
        ]),

        ("go/insecure-temp-file",
        [
            "{ os.Create(\"/tmp/app.lock\") }",
            "{ os.WriteFile(filepath.Join(os.TempDir(), \"app.pid\"), b, 0600) }",
        ],
        [
            "{ os.CreateTemp(\"\", \"app\") }",
            "{ os.Create(filepath.Join(dir, \"app.pid\")) }",
            "func f(id string) { os.Create(filepath.Join(os.TempDir(), id)) }",
        ]),

        ("go/weak-cipher",
        [
            "{ des.NewCipher(key) }",
            "{ rc4.NewCipher(key) }",
            "{ rsa.EncryptPKCS1v15(rand.Reader, pub, m) }",
            "func f(k, p, o []byte) { b, _ := aes.NewCipher(k); for i := 0; i < len(p); i += 16 { b.Encrypt(o[i:], p[i:]) } }",
        ],
        [
            "{ aes.NewCipher(key) }",
            "{ rsa.EncryptOAEP(sha256.New(), rand.Reader, pub, m, nil) }",
            "func f(k, p, o []byte) { b, _ := aes.NewCipher(k); b.Encrypt(o, p) }",
        ]),

        ("go/jwt-validation-disabled",
        [
            "{ jwt.NewWithClaims(jwt.SigningMethodNone, c) }",
            "func f(p *jwt.Parser, s string) { p.ParseUnverified(s, c) }",
        ],
        [
            "{ jwt.NewWithClaims(jwt.SigningMethodHS256, c) }",
            "{ jwt.Parse(s, key) }",
        ]),

        ("go/hardcoded-ip",
        [
            "var host = \"10.20.30.40\"",
            "var u = \"http://172.16.4.9:8080/x\"",
        ],
        [
            "var host = \"127.0.0.1\"",
            "var version = \"1.2.3.4\"",
            "var network = \"10.0.0.0/8\"",
            "var doc = \"192.0.2.10\"",
        ]),

        ("go/check-then-create-file",
        [
            "{ if _, err := os.Stat(p); os.IsNotExist(err) { os.Create(p) } }",
            "{ _, err := os.Stat(p); if errors.Is(err, os.ErrNotExist) { os.WriteFile(p, b, 0600) } }",
        ],
        [
            "{ if _, err := os.Stat(p); os.IsNotExist(err) { os.MkdirAll(p, 0750) } }",
            "{ if _, err := os.Stat(p); err == nil { os.Create(other) } }",
            "{ os.OpenFile(p, os.O_CREATE|os.O_EXCL, 0600) }",
        ]),
    ];
}
