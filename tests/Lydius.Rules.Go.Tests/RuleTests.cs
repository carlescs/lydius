using System.Text.RegularExpressions;
using Lydius.Analyzers.Go;
using Lydius.Core.Findings;

namespace Lydius.Rules.Go.Tests;

/// <summary>
/// Each rule on small Go snippets: the statements of a function when they start with a brace, a whole file when they start with
/// <c>package</c>, else declarations after the usual imports. Credential-shaped snippets contain <c>@@</c>, removed before
/// analysis, so neither the secrets analyzer nor the C# rules flag these files when Lydius scans its own repository.
/// </summary>
public sealed partial class RuleTests
{
    public static TheoryData<string, string> Positives => Cases(c => c.Reported);

    public static TheoryData<string, string> NearMisses => Cases(c => c.Ignored);

    [Theory]
    [MemberData(nameof(Positives))]
    public void Reports(string rule, string code) => Assert.Contains(Analyze(code), f => f.RuleId == rule);

    [Theory]
    [MemberData(nameof(NearMisses))]
    public void Leaves_alone(string rule, string code) => Assert.DoesNotContain(Analyze(code), f => f.RuleId == rule);

    [Fact]
    public void Every_rule_has_positive_and_near_miss_cases()
    {
        var ids = TestRules.All.Select(r => r.Id).Order(StringComparer.Ordinal).ToList();

        Assert.Equal(ids, AllCases.Where(c => c.Reported.Length > 0 && c.Ignored.Length > 0).Select(c => c.Rule).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("go/insecure-cookie", "{ http.SetCookie(w, &http.Cookie{Name: \"a\", Value: v}) }")]
    [InlineData("go/tls-validation-disabled", "var c = &tls.Config{InsecureSkipVerify: true}")]
    [InlineData("go/hardcoded-credential", "const password = \"hunter@@22\"")]
    public void Security_rules_leave_test_files_alone(string rule, string code)
    {
        Assert.Contains(Analyze(code), f => f.RuleId == rule);
        Assert.DoesNotContain(Analyze(code, "store/orders_test.go"), f => f.RuleId == rule);
    }

    [Fact]
    public void Only_asking_whether_a_file_exists_is_less_severe()
    {
        Assert.Equal(Severity.High, Assert.Single(Analyze("func h(w http.ResponseWriter, r *http.Request) { os.Open(r.FormValue(\"f\")) }"), f => f.RuleId == "go/path-traversal").Severity);
        Assert.Equal(Severity.Medium, Assert.Single(Analyze("func h(w http.ResponseWriter, r *http.Request) { os.Stat(r.FormValue(\"f\")) }"), f => f.RuleId == "go/path-traversal").Severity);
    }

    private static (string Rule, string[] Reported, string[] Ignored)[] AllCases => [.. SecurityCases, .. QualityCases];

    private static TheoryData<string, string> Cases(Func<(string Rule, string[] Reported, string[] Ignored), string[]> snippets)
    {
        var data = new TheoryData<string, string>();
        foreach (var rule in AllCases)
        {
            foreach (var snippet in snippets(rule))
            {
                data.Add(rule.Rule, snippet);
            }
        }

        return data;
    }

    private static List<Finding> Analyze(string code, string path = "store/orders.go") =>
        new GoAnalyzer(TestRules.All).Analyze(TestFile().IsMatch(code) ? "store/orders_test.go" : path, Source(code.Replace("@@", string.Empty, StringComparison.Ordinal)), TestContext.Current.CancellationToken);

    private static string Source(string code)
    {
        if (code.StartsWith("package ", StringComparison.Ordinal) || code.StartsWith("//", StringComparison.Ordinal))
        {
            return code;
        }

        return Imports + (code.StartsWith("{ ", StringComparison.Ordinal) ? $"func sample() {code}\n" : code + "\n");
    }

    [GeneratedRegex(@"\*testing\.[TBF]\b")]
    private static partial Regex TestFile();

    private const string Imports = """
        // Copyright of the sample.
        package store

        import (
        	"archive/tar"
        	"archive/zip"
        	"bytes"
        	"context"
        	"crypto/aes"
        	"crypto/cipher"
        	"crypto/des"
        	"crypto/dsa"
        	"crypto/hmac"
        	"crypto/md5"
        	"crypto/rand"
        	"crypto/rc4"
        	"crypto/rsa"
        	"crypto/sha1"
        	"crypto/sha256"
        	"crypto/tls"
        	"database/sql"
        	"encoding/gob"
        	"encoding/json"
        	"errors"
        	"fmt"
        	"io"
        	"log"
        	mathrand "math/rand"
        	"net/http"
        	"net/url"
        	"os"
        	"os/exec"
        	"path/filepath"
        	"reflect"
        	"runtime"
        	"runtime/debug"
        	"strconv"
        	"strings"
        	"sync/atomic"
        	"testing"
        	"time"

        	"github.com/antchfx/xmlquery"
        	"github.com/gin-gonic/gin"
        	"github.com/golang-jwt/jwt/v5"
        	"golang.org/x/crypto/argon2"
        	"golang.org/x/crypto/bcrypt"
        	"golang.org/x/crypto/pbkdf2"
        	"golang.org/x/crypto/scrypt"
        	"golang.org/x/crypto/ssh"
        	"google.golang.org/grpc"
        )


        """;
}
