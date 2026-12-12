namespace VulnerableApp.Async;

public static class Disposal
{
    public static Stream OpenLog(string path)
    {
        using var stream = File.OpenRead(path);
        return stream; // NOSONAR: bad on purpose, Lydius must report it
    }

    public static Task<string> Download(string url)
    {
        using var client = new HttpClient();
        return client.GetStringAsync(url); // NOSONAR: bad on purpose, Lydius must report it
    }

    public static string ReadTwice(string path)
    {
        var reader = new StreamReader(path);
        var first = reader.ReadLine();
        reader.Dispose();
        return first + reader.ReadLine(); // NOSONAR: bad on purpose, Lydius must report it
    }

    // Safe: handed over without using, awaited, used before disposing.
    public static Stream OpenLogSafely(string path) => File.OpenRead(path);

    public static async Task<string> DownloadSafely(string url)
    {
        using var client = new HttpClient();
        return await client.GetStringAsync(url);
    }

    public static string ReadOnce(string path)
    {
        var reader = new StreamReader(path);
        var first = reader.ReadLine();
        reader.Dispose();
        return first ?? string.Empty;
    }
}

public class NativeBuffer : IDisposable
{
    private IntPtr handle = System.Runtime.InteropServices.Marshal.AllocHGlobal(64);

    ~NativeBuffer() => Release();

    public void Dispose() => Release(); // NOSONAR: bad on purpose, Lydius must report it (no GC.SuppressFinalize)

    protected virtual void Release()
    {
        System.Runtime.InteropServices.Marshal.FreeHGlobal(handle);
        handle = IntPtr.Zero;
    }
}

public sealed class CountingStream(Stream inner) : MemoryStream
{
    public Stream Inner { get; } = inner;

    protected override void Dispose(bool disposing) // NOSONAR: bad on purpose, Lydius must report it
    {
        if (disposing)
        {
            Inner.Dispose();
        }
    }
}
