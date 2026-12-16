using Lydius.Analyzers.Sca.Lockfiles;
using Lydius.Core.Dependencies;
using Lydius.Testing;

namespace Lydius.Analyzers.Sca.Tests;

/// <summary>The Maven and Gradle readers on <c>tests/fixtures/sca/maven-app</c>, <c>maven-modules</c> and <c>gradle-app</c>.</summary>
public sealed class MavenParserTests
{
    [Fact]
    public void Dependency_tree_reads_direct_and_transitive_dependencies_and_who_brings_them_in()
    {
        var parsed = MavenDependencyTreeParser.Read(Read("maven-app", "dependency-tree.txt"), "maven-app/pom.xml");

        Assert.Equal(
            [
                ("junit:junit", "4.13.2", true),
                ("org.apache.logging.log4j:log4j-api", "2.14.1", false),
                ("org.apache.logging.log4j:log4j-core", "2.14.1", true),
                ("org.hamcrest:hamcrest-core", "1.3", false),
                ("org.springframework:spring-beans", "5.3.17", false),
                ("org.springframework:spring-core", "5.3.17", false),
                ("org.springframework:spring-jcl", "5.3.17", false),
                ("org.springframework:spring-webmvc", "5.3.17", true),
            ],
            parsed.Dependencies.Select(d => (d.Name, d.Version, d.IsDirect)));
        Assert.All(parsed.Dependencies, d => Assert.Equal(("maven-app/pom.xml", Ecosystem.Maven), (d.ManifestPath, d.Ecosystem)));
        Assert.Equal(
            ["org.springframework:spring-beans@5.3.17", "org.springframework:spring-core@5.3.17"],
            Children(parsed.Dependencies, "org.springframework:spring-webmvc"));
        Assert.Equal(
            [[new PackageRef("org.springframework:spring-webmvc", "5.3.17"), new PackageRef("org.springframework:spring-beans", "5.3.17")]],
            parsed.Graph.FindPaths(Ecosystem.Maven, "org.springframework:spring-beans", ["5.3.17"]));
    }

    [Fact]
    public void Dependency_tree_ignores_log_prefixes_and_verbose_notes_and_reads_every_module()
    {
        const string text = """
            [INFO] com.example:a:jar:1.0
            [INFO] \- org.yaml:snakeyaml:jar:1.33:compile
            [INFO] com.example:b:war:1.0
            [INFO] +- com.fasterxml.jackson.core:jackson-databind:jar:2.13.0:compile (version managed from 2.12.0)
            [INFO] |  \- com.fasterxml.jackson.core:jackson-core:jar:2.13.0:compile
            [INFO] \- io.netty:netty-transport-native-epoll:jar:linux-x86_64:4.1.100.Final:runtime
            """;

        var parsed = MavenDependencyTreeParser.Read(text, "pom.xml");

        Assert.Equal(
            [
                ("com.fasterxml.jackson.core:jackson-core", "2.13.0", false),
                ("com.fasterxml.jackson.core:jackson-databind", "2.13.0", true),
                ("io.netty:netty-transport-native-epoll", "4.1.100.Final", true),
                ("org.yaml:snakeyaml", "1.33", true),
            ],
            parsed.Dependencies.Select(d => (d.Name, d.Version, d.IsDirect)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("hello world")]
    [InlineData("+- org.yaml:snakeyaml:jar:1.33:compile")]
    public void Text_that_is_not_a_dependency_tree_throws_format_exception(string text) =>
        Assert.Throws<LockfileFormatException>(() => MavenDependencyTreeParser.Read(text, "pom.xml"));

    [Fact]
    public void Pom_reads_direct_dependencies_with_versions_from_properties_and_the_parents_dependency_management()
    {
        var root = TestPaths.Fixture("sca", "maven-modules");
        var path = Path.Combine(root, "api", "pom.xml");

        var parsed = MavenPomParser.Read(File.ReadAllText(path), "maven-modules/api/pom.xml", path, p => File.Exists(p) ? File.ReadAllText(p) : null);

        // spring-boot-starter-web comes from an imported BOM and guava's version is a range: only Maven can resolve them.
        Assert.Equal(
            [
                ("com.example.modules:core", "2.1.0"),
                ("org.apache.logging.log4j:log4j-core", "2.14.0"),
                ("org.springframework:spring-beans", "5.3.16"),
            ],
            parsed.Dependencies.Select(d => (d.Name, d.Version)));
        Assert.All(parsed.Dependencies, d => Assert.True(d.IsDirect));
    }

    [Fact]
    public void Pom_without_its_parent_keeps_only_dependencies_it_versions_itself()
    {
        const string xml = """
            <project>
              <parent><groupId>org.springframework.boot</groupId><artifactId>spring-boot-starter-parent</artifactId><version>3.2.0</version><relativePath/></parent>
              <artifactId>app</artifactId>
              <properties><snakeyaml.version>1.33</snakeyaml.version></properties>
              <dependencies>
                <dependency><groupId>org.springframework.boot</groupId><artifactId>spring-boot-starter-web</artifactId></dependency>
                <dependency><groupId>org.yaml</groupId><artifactId>snakeyaml</artifactId><version>${snakeyaml.version}</version></dependency>
                <dependency><groupId>org.example</groupId><artifactId>x</artifactId><version>${unknown}</version></dependency>
              </dependencies>
            </project>
            """;

        var parsed = MavenPomParser.Read(xml, "pom.xml", "/repo/pom.xml", _ => throw new InvalidOperationException("relativePath is empty"));

        Assert.Equal([("org.yaml:snakeyaml", "1.33")], parsed.Dependencies.Select(d => (d.Name, d.Version)));
    }

    [Theory]
    [InlineData("<project")]
    [InlineData("<settings/>")]
    public void Invalid_poms_throw_format_exception(string xml) =>
        Assert.Throws<LockfileFormatException>(() => MavenPomParser.Read(xml, "pom.xml", "/repo/pom.xml", _ => null));

    [Fact]
    public void Gradle_lockfile_reads_every_module_and_marks_those_the_build_script_names_direct()
    {
        var parsed = GradleLockfileParser.Read(Read("gradle-app", "gradle.lockfile"), "gradle-app/gradle.lockfile", Read("gradle-app", "build.gradle.kts"));

        Assert.Equal(
            [
                ("com.google.guava:failureaccess", "1.0.1", false),
                ("com.google.guava:guava", "31.1-jre", true),
                ("org.apache.logging.log4j:log4j-api", "2.14.1", false),
                ("org.apache.logging.log4j:log4j-core", "2.14.1", true),
                ("org.springframework:spring-beans", "5.3.18", true),
            ],
            parsed.Dependencies.Select(d => (d.Name, d.Version, d.IsDirect)));
    }

    [Fact]
    public void Gradle_lockfile_without_a_build_script_counts_every_module_as_direct()
    {
        var parsed = GradleLockfileParser.Read("org.yaml:snakeyaml:1.33=runtimeClasspath\nempty=\n", "gradle.lockfile");

        Assert.True(Assert.Single(parsed.Dependencies).IsDirect);
    }

    [Fact]
    public void Invalid_gradle_lockfiles_throw_format_exception() =>
        Assert.Throws<LockfileFormatException>(() => GradleLockfileParser.Read("{ \"version\": 1 }", "gradle.lockfile"));

    private static IEnumerable<string> Children(IReadOnlyList<Dependency> deps, string name) =>
        deps.Single(d => d.Name == name).DependsOn.Select(c => $"{c.Name}@{c.Version}");

    private static string Read(params string[] path) => File.ReadAllText(TestPaths.Fixture(["sca", .. path]));
}
