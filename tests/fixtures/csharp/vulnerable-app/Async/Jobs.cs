namespace VulnerableApp.Async;

public sealed class Jobs
{
    private readonly HttpClient client = new();

    public async void Refresh() => await Task.Delay(10); // NOSONAR: bad on purpose, Lydius must report it

    public async Task<string> FetchAsync(Task<string> pending)
    {
        await Task.Yield();
        return pending.Result;
    }

    public void Start() => SaveAsync();

    public string ReadAll(string path)
    {
        var reader = new StreamReader(path); // NOSONAR: bad on purpose, Lydius must report it
        return reader.ReadToEnd();
    }

    public Task<string> Get(string url) => client.GetStringAsync(url);

    // Safe: awaited, discarded on purpose, disposed, an event handler.
    public async Task<string> FetchSafelyAsync(Task<string> pending) => await pending;

    public void StartInBackground() => _ = SaveAsync();

    public string ReadAllSafely(string path)
    {
        using var reader = new StreamReader(path);
        return reader.ReadToEnd();
    }

    public async void OnTick(object? sender, EventArgs e) => await SaveAsync();

    private static Task SaveAsync() => Task.CompletedTask;
}
