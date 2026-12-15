namespace Lydius.Core.Contracts;

/// <summary>
/// Architecture metrics of a scan: coupling and cohesion at module (namespace/directory) and type level.
/// </summary>
public sealed record UploadedArchitectureMetrics(
    IReadOnlyList<UploadedModuleMetrics> Modules,
    IReadOnlyList<UploadedTypeMetrics> Types,
    IReadOnlyList<UploadedArchitectureEdge>? ModuleEdges = null,
    IReadOnlyList<UploadedArchitectureEdge>? TypeEdges = null)
{
    public const int MaxModules = 50_000;
    public const int MaxTypes = 200_000;
    public const int MaxEdges = 500_000;
    public const int MaxNameLength = 1000;
    public const int MaxPathLength = 1000;

    public static UploadedArchitectureMetrics Empty { get; } = new([], [], [], []);

    public bool IsEmpty => Modules.Count == 0 && Types.Count == 0;

    /// <summary>Combines metrics from multiple language analyzers; returns null when all parts are empty.</summary>
    public static UploadedArchitectureMetrics? Merge(params UploadedArchitectureMetrics?[] parts)
    {
        var modules = new List<UploadedModuleMetrics>();
        var types = new List<UploadedTypeMetrics>();
        var moduleEdges = new List<UploadedArchitectureEdge>();
        var typeEdges = new List<UploadedArchitectureEdge>();
        foreach (var part in parts)
        {
            if (part is null)
            {
                continue;
            }

            modules.AddRange(part.Modules);
            types.AddRange(part.Types);
            if (part.ModuleEdges is { Count: > 0 })
            {
                moduleEdges.AddRange(part.ModuleEdges);
            }
            if (part.TypeEdges is { Count: > 0 })
            {
                typeEdges.AddRange(part.TypeEdges);
            }
        }

        return modules.Count == 0 && types.Count == 0
            ? null
            : new UploadedArchitectureMetrics(modules, types, moduleEdges, typeEdges);
    }
}

/// <summary>Directed dependency edge between two modules or two types within the workspace.</summary>
/// <param name="Source">Source module name or type key (<c>Namespace::Name</c>).</param>
/// <param name="Target">Target module name or type key (<c>Namespace::Name</c>).</param>
/// <param name="Language">Language identifier (e.g. "csharp", "typescript").</param>
/// <param name="Weight">Number of references from source to target.</param>
public sealed record UploadedArchitectureEdge(
    string Source,
    string Target,
    string Language,
    int Weight = 1);

/// <summary>Coupling and abstractness metrics for a namespace (C#) or module directory (TypeScript/JavaScript).</summary>
/// <param name="Name">Namespace or module path.</param>
/// <param name="Language">Language identifier (e.g. "csharp", "typescript").</param>
/// <param name="TypeCount">Total types declared in this module.</param>
/// <param name="AbstractTypeCount">Interfaces and abstract classes in this module.</param>
/// <param name="AfferentCoupling">Ca: external types that depend on types in this module.</param>
/// <param name="EfferentCoupling">Ce: external types that types in this module depend on.</param>
/// <param name="Instability">I = Ce / (Ca + Ce), 0.0 when Ca + Ce == 0.</param>
/// <param name="Abstractness">A = AbstractTypeCount / TypeCount, 0.0 when TypeCount == 0.</param>
/// <param name="Distance">Distance from main sequence: |A + I - 1|.</param>
public sealed record UploadedModuleMetrics(
    string Name,
    string Language,
    int TypeCount,
    int AbstractTypeCount,
    int AfferentCoupling,
    int EfferentCoupling,
    double Instability,
    double Abstractness,
    double Distance);

/// <summary>Coupling and cohesion metrics for a single type (class, struct, record, interface).</summary>
/// <param name="Name">Type name (including containing type if nested).</param>
/// <param name="Namespace">Enclosing namespace or module path.</param>
/// <param name="FilePath">Path relative to the repository root.</param>
/// <param name="Line">1-based start line of the type declaration.</param>
/// <param name="Language">Language identifier (e.g. "csharp", "typescript").</param>
/// <param name="Kind">Type kind (e.g. "class", "interface", "struct", "record").</param>
/// <param name="MethodCount">Number of methods (constructors left out; in C#, properties with a body that use state or another member) analyzed for cohesion.</param>
/// <param name="FieldCount">Number of fields, auto-properties and (C#) primary-constructor parameters analyzed for cohesion.</param>
/// <param name="AfferentCoupling">Ca: distinct types in the workspace that depend on this type.</param>
/// <param name="EfferentCoupling">Ce: distinct non-primitive types referenced by this type.</param>
/// <param name="Instability">I = Ce / (Ca + Ce), 0.0 when Ca + Ce == 0.</param>
/// <param name="Lcom4">Lack of Cohesion of Methods (connected components of methods sharing fields/calls). 0 when no methods, 1 is cohesive, >1 indicates multiple responsibilities.</param>
public sealed record UploadedTypeMetrics(
    string Name,
    string Namespace,
    string FilePath,
    int Line,
    string Language,
    string Kind,
    int MethodCount,
    int FieldCount,
    int AfferentCoupling,
    int EfferentCoupling,
    double Instability,
    int Lcom4);

/// <summary>Aggregate architecture metrics stored on an analysis for quick display and trending.</summary>
public sealed record ArchitectureMetricsSummary(
    int ModuleCount,
    int TypeCount,
    double AverageInstability,
    double AverageDistance,
    double MaxDistance,
    int MaxCoupling,
    int MaxLcom4,
    int LowCohesionTypes)
{
    public static ArchitectureMetricsSummary Of(UploadedArchitectureMetrics metrics)
    {
        ArgumentNullException.ThrowIfNull(metrics);
        var moduleCount = metrics.Modules.Count;
        var typeCount = metrics.Types.Count;

        var avgInstability = AverageInstabilityOf(metrics);

        var avgDistance = moduleCount > 0 ? Math.Round(metrics.Modules.Average(m => m.Distance), 3) : 0.0;
        var maxDistance = moduleCount > 0 ? Math.Round(metrics.Modules.Max(m => m.Distance), 3) : 0.0;
        var maxCoupling = typeCount > 0 ? metrics.Types.Max(t => t.EfferentCoupling) : 0;
        var maxLcom4 = typeCount > 0 ? metrics.Types.Max(t => t.Lcom4) : 0;
        var lowCohesionTypes = metrics.Types.Count(t => t.Lcom4 > 1);

        return new ArchitectureMetricsSummary(
            moduleCount,
            typeCount,
            avgInstability,
            avgDistance,
            maxDistance,
            maxCoupling,
            maxLcom4,
            lowCohesionTypes);
    }

    private static double AverageInstabilityOf(UploadedArchitectureMetrics metrics)
    {
        if (metrics.Modules.Count > 0)
        {
            return Math.Round(metrics.Modules.Average(m => m.Instability), 3);
        }

        return metrics.Types.Count > 0 ? Math.Round(metrics.Types.Average(t => t.Instability), 3) : 0.0;
    }
}
