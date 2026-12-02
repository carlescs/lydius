using System.Net;

namespace VulnerableApp.Security;

public static class Credentials
{
    private const string AdminPassword = "hunter2";

    public static NetworkCredential Service() => new("svc-reports", "Summer2024");

    public static string ProductionDatabase() => "Server=db.prod.internal;Database=shop;User Id=app;Password=Winter2025;";

    public static string LocalDatabase() => "Host=localhost;Database=shop;Username=dev;Password=devpass1;";

    // Safe: read from the environment.
    public static string FromEnvironment() => Environment.GetEnvironmentVariable("SHOP_DB_PASSWORD") ?? string.Empty;

    public static bool IsAdmin(string password) => password == AdminPassword;
}
