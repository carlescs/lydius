using System.Runtime.Serialization.Formatters.Binary;
using System.Text.Json;

namespace VulnerableApp.Legacy;

public static class SessionStore
{
    public static object Load(Stream stream)
    {
        var formatter = new BinaryFormatter();
        return formatter.Deserialize(stream);
    }

    // Safe.
    public static T? LoadJson<T>(Stream stream) => JsonSerializer.Deserialize<T>(stream);
}
