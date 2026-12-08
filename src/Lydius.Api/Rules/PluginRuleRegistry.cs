using Lydius.Plugins;

namespace Lydius.Api.Rules;

/// <summary>
/// The server's rules, read from the plugins folder (<c>Lydius:Plugins:Path</c>, <c>LYDIUS_PLUGINS</c>, or <c>plugins</c> next
/// to the API) without running plugin code (ADR 0040). It reads the folder again when it changes, or on
/// <c>POST /api/admin/plugins/reload</c>, so plugins come and go without a restart.
/// </summary>
internal sealed partial class PluginRuleRegistry : IRuleRegistry, IDisposable
{
    private static readonly TimeSpan ReloadDelay = TimeSpan.FromSeconds(1);

    private readonly ILogger<PluginRuleRegistry> logger;
    private readonly FileSystemWatcher? watcher;
    private readonly Timer reloadTimer;
    private readonly Lock reloadLock = new();
    private RuleRegistry current = RuleRegistry.Empty;

    private static string ConfiguredPath(IConfiguration configuration)
    {
        if (configuration["Lydius:Plugins:Path"] is { Length: > 0 } configured)
        {
            return configured;
        }

        return Environment.GetEnvironmentVariable(PluginCatalog.PathVariable) is { Length: > 0 } variable
            ? variable
            : PluginCatalog.DefaultPath;
    }

    public PluginRuleRegistry(IConfiguration configuration, ILogger<PluginRuleRegistry> logger)
    {
        this.logger = logger;
        PluginsPath = Path.GetFullPath(ConfiguredPath(configuration));
        reloadTimer = new Timer(_ => Reload(), null, Timeout.Infinite, Timeout.Infinite);
        Reload();

        if (Directory.Exists(PluginsPath))
        {
            watcher = new FileSystemWatcher(PluginsPath) { IncludeSubdirectories = true, EnableRaisingEvents = true };
            watcher.Created += OnChanged;
            watcher.Changed += OnChanged;
            watcher.Deleted += OnChanged;
            watcher.Renamed += OnChanged;
        }
        else
        {
            LogMissingFolder(logger, PluginsPath);
        }
    }

    public string PluginsPath { get; }

    public IReadOnlyList<RuleDefinition> All => current.All;

    public IReadOnlyList<PluginInfo> Plugins => current.Plugins;

    public IReadOnlyList<PluginProblem> Problems => current.Problems;

    public RuleDefinition? Find(string id) => current.Find(id);

    /// <summary>Reads the plugins folder again and swaps the rules in one step.</summary>
    public RuleRegistry Reload()
    {
        lock (reloadLock)
        {
            var registry = new RuleRegistry(PluginCatalog.Read(PluginsPath));
            current = registry;
            LogLoaded(logger, registry.Plugins.Count, registry.All.Count - 1, PluginsPath);
            foreach (var problem in registry.Problems)
            {
                LogProblem(logger, problem.Path, problem.Message);
            }

            return registry;
        }
    }

    // Copying a plugin raises several events; reload once they settle.
    private void OnChanged(object sender, FileSystemEventArgs e) => reloadTimer.Change(ReloadDelay, Timeout.InfiniteTimeSpan);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Plugins folder {Path} does not exist: only dependency advisories are listed.")]
    private static partial void LogMissingFolder(ILogger logger, string path);

    [LoggerMessage(Level = LogLevel.Information, Message = "Loaded {Plugins} rule plugin(s) with {Rules} rule(s) from {Path}.")]
    private static partial void LogLoaded(ILogger logger, int plugins, int rules, string path);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Plugin {Path} left out: {Message}")]
    private static partial void LogProblem(ILogger logger, string path, string message);

    public void Dispose()
    {
        watcher?.Dispose();
        reloadTimer.Dispose();
    }
}
