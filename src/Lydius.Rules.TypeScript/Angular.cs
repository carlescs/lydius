using Lydius.Analyzers.TypeScript.Syntax;

namespace Lydius.Rules.TypeScript;

/// <summary>What Angular classes look like in syntax.</summary>
internal static class Angular
{
    /// <summary>The lifecycle methods and the interface that declares each.</summary>
    public static IReadOnlyDictionary<string, string> Hooks { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["ngOnInit"] = "OnInit",
        ["ngOnDestroy"] = "OnDestroy",
        ["ngOnChanges"] = "OnChanges",
        ["ngDoCheck"] = "DoCheck",
        ["ngAfterContentInit"] = "AfterContentInit",
        ["ngAfterContentChecked"] = "AfterContentChecked",
        ["ngAfterViewInit"] = "AfterViewInit",
        ["ngAfterViewChecked"] = "AfterViewChecked",
    };

    /// <summary>Whether a class is a component, directive, pipe or service.</summary>
    public static bool IsDecorated(TsNode? type) => type is not null
        && (Ts.Decorator(type, "Component") ?? Ts.Decorator(type, "Directive") ?? Ts.Decorator(type, "Pipe") ?? Ts.Decorator(type, "Injectable")) is not null;
}
