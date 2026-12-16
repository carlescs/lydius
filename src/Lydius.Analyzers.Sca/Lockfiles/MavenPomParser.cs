using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Lydius.Core.Dependencies;

namespace Lydius.Analyzers.Sca.Lockfiles;

/// <summary>
/// Reads the direct dependencies of a Maven <c>pom.xml</c>, for projects whose build does not write a dependency tree
/// (<see cref="MavenDependencyTreeParser"/>). Versions come from the dependency, its <c>dependencyManagement</c> entry,
/// or the same in parent POMs found in the repository (<c>relativePath</c>, by default <c>../pom.xml</c>), with
/// <c>${property}</c>, <c>${project.version}</c> and <c>${project.parent.version}</c> resolved. A dependency whose
/// version is a range, comes from an imported BOM or a parent outside the repository, or uses an unknown property is
/// left out: only Maven can resolve it. Transitive dependencies are not known.
/// </summary>
public static partial class MavenPomParser
{
    public const string FileName = "pom.xml";

    private const int MaxParents = 10;

    /// <param name="readFile">Reads another POM by absolute path, or returns null when it does not exist.</param>
    /// <param name="path">The POM's absolute path, to find its parents.</param>
    public static ParsedLockfile Read(string xml, string manifestPath, string path, Func<string, string?> readFile)
    {
        ArgumentNullException.ThrowIfNull(readFile);
        var chain = Chain(Load(xml, manifestPath), path, readFile);
        var properties = Properties(chain);
        var managed = Managed(chain, properties);

        var graph = new DependencyGraph();
        var dependencies = new List<Dependency>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var dependency in chain.SelectMany(Dependencies))
        {
            if (Coordinates(dependency, properties) is not { } name || !seen.Add(name)
                || Resolve(Text(dependency, "version") ?? managed.GetValueOrDefault(name), properties) is not { } version)
            {
                continue;
            }

            graph.AddNode(Ecosystem.Maven, name, version, isRoot: true);
            dependencies.Add(new Dependency(Ecosystem.Maven, name, version, IsDirect: true, manifestPath));
        }

        return new ParsedLockfile(graph.Link([.. dependencies.OrderBy(d => d.Name, StringComparer.Ordinal)]), graph);
    }

    /// <summary>The POM and its parents inside the workspace, nearest first.</summary>
    private static List<XElement> Chain(XElement pom, string path, Func<string, string?> readFile)
    {
        var chain = new List<XElement> { pom };
        var current = path;
        while (chain.Count <= MaxParents && Parent(chain[^1], current) is { } parentPath && readFile(parentPath) is { } parentXml)
        {
            try
            {
                chain.Add(Load(parentXml, parentPath));
            }
            catch (LockfileFormatException)
            {
                break; // an unreadable parent: its properties stay unknown
            }

            current = parentPath;
        }

        return chain;
    }

    /// <summary>Versions from <c>dependencyManagement</c>, the POM's own over its parents'; BOM imports are skipped.</summary>
    private static Dictionary<string, string> Managed(List<XElement> chain, Dictionary<string, string> properties)
    {
        var managed = new Dictionary<string, string>(StringComparer.Ordinal);
        var entries = Enumerable.Reverse(chain).SelectMany(pom => Dependencies(Child(pom, "dependencyManagement")));
        foreach (var dependency in entries)
        {
            if (Coordinates(dependency, properties) is { } name && Text(dependency, "version") is { } version && Text(dependency, "scope") != "import")
            {
                managed[name] = version;
            }
        }

        return managed;
    }

    private static XElement Load(string xml, string manifestPath)
    {
        try
        {
            using var reader = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            var root = XDocument.Load(reader).Root;
            if (root?.Name.LocalName != "project")
            {
                throw new LockfileFormatException($"{manifestPath} is not a Maven POM.");
            }

            return root;
        }
        catch (XmlException ex)
        {
            throw new LockfileFormatException($"{manifestPath} is not valid XML.", ex);
        }
    }

    /// <summary>The parent POM's path, when the POM names a parent.</summary>
    private static string? Parent(XElement pom, string path)
    {
        if (Child(pom, "parent") is not { } parent)
        {
            return null;
        }

        var relative = Text(parent, "relativePath");
        if (relative is { Length: 0 })
        {
            return null; // <relativePath/>: the parent comes from a repository
        }

        var target = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, relative ?? "../pom.xml"));
        return target.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) ? target : Path.Combine(target, FileName);
    }

    /// <summary>The properties a POM sees: its own over its parents', and project.version and friends.</summary>
    private static Dictionary<string, string> Properties(List<XElement> chain)
    {
        var properties = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pom in Enumerable.Reverse(chain))
        {
            foreach (var property in Child(pom, "properties")?.Elements() ?? [])
            {
                properties[property.Name.LocalName] = property.Value.Trim();
            }
        }

        var project = chain[0];
        var parent = Child(project, "parent");
        if ((Text(project, "version") ?? (parent is null ? null : Text(parent, "version"))) is { } version)
        {
            properties["project.version"] = properties["pom.version"] = properties["version"] = version;
        }

        if ((Text(project, "groupId") ?? (parent is null ? null : Text(parent, "groupId"))) is { } group)
        {
            properties["project.groupId"] = group;
        }

        if (parent is not null && Text(parent, "version") is { } parentVersion)
        {
            properties["project.parent.version"] = parentVersion;
        }

        return properties;
    }

    /// <summary>The value with its properties filled in; null when empty, a range or holding an unknown property.</summary>
    private static string? Resolve(string? version, Dictionary<string, string> properties)
    {
        for (var i = 0; version is not null && version.Contains("${", StringComparison.Ordinal) && i < 5; i++)
        {
            version = Property().Replace(version, m => properties.GetValueOrDefault(m.Groups[1].Value, m.Value));
        }

        return version is null || version.Contains("${", StringComparison.Ordinal) || version.IndexOfAny(['[', ']', '(', ')', ',']) >= 0
            || version.Length == 0
            ? null
            : version;
    }

    private static IEnumerable<XElement> Dependencies(XElement? owner) =>
        Child(owner, "dependencies")?.Elements().Where(e => e.Name.LocalName == "dependency") ?? [];

    /// <summary><c>groupId:artifactId</c>, with properties (<c>${project.groupId}</c>) filled in.</summary>
    private static string? Coordinates(XElement dependency, Dictionary<string, string> properties) =>
        Resolve(Text(dependency, "groupId"), properties) is { } group && Resolve(Text(dependency, "artifactId"), properties) is { } artifact
            ? $"{group}:{artifact}"
            : null;

    private static XElement? Child(XElement? element, string name) => element?.Elements().FirstOrDefault(e => e.Name.LocalName == name);

    private static string? Text(XElement element, string name) => Child(element, name)?.Value.Trim();

    [GeneratedRegex(@"\$\{([^}]+)\}")]
    private static partial Regex Property();
}
