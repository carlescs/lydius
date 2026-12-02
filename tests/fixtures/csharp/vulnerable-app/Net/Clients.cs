using System.Net.Security;

namespace VulnerableApp.Net;

public static class Clients
{
    public static HttpClient Insecure() => new(new HttpClientHandler
    {
        ServerCertificateCustomValidationCallback = (_, _, _, _) => true,
    });

    public static SslStream InsecureStream(Stream inner) => new(inner, false, AcceptAll);

    // Safe: only accepts certificates without errors.
    public static HttpClient Strict() => new(new HttpClientHandler
    {
        ServerCertificateCustomValidationCallback = (_, _, _, errors) => errors == SslPolicyErrors.None,
    });

    private static bool AcceptAll(object sender, System.Security.Cryptography.X509Certificates.X509Certificate? certificate,
        System.Security.Cryptography.X509Certificates.X509Chain? chain, SslPolicyErrors errors) => true;
}
