using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Lydius.Api.Tests;

/// <summary>
/// Stands in for an OpenID Connect provider at <see cref="Authority"/>: discovery, keys and a token endpoint that checks
/// the client's secret, the redirect URI and the PKCE verifier before it signs an ID token. <see cref="Authorize"/> plays
/// the person signing in at the provider.
/// </summary>
internal sealed class FakeIdentityProvider : HttpMessageHandler
{
    public const string Authority = "https://idp.example.test/realm";
    public const string ClientId = "lydius-client";
    public const string ClientSecret = "fake-client-secret";

    private static readonly string[] Code = ["code"];
    private static readonly string[] Public = ["public"];
    private static readonly string[] Rs256 = ["RS256"];
    private static readonly string[] AuthMethods = ["client_secret_basic", "client_secret_post"];

    private readonly RSA key = RSA.Create(2048);
    private readonly ConcurrentDictionary<string, Grant> grants = new();

    /// <summary>Changes the nonce in issued tokens, to test that Lydius notices.</summary>
    public string? NonceOverride { get; set; }

    /// <summary>How the client authenticated at the token endpoint, last time.</summary>
    public string? LastClientAuthentication { get; private set; }

    /// <summary>
    /// The person signs in as <paramref name="subject"/> at the authorization URL Lydius gave; returns the callback path
    /// and query the provider redirects the browser to.
    /// </summary>
    public string Authorize(string authorizationUrl, string subject, string? email = null, string? name = null, string? preferredUserName = null)
    {
        var url = new Uri(authorizationUrl);
        Assert.Equal($"{Authority}/authorize", url.GetLeftPart(UriPartial.Path));
        var query = QueryHelpers.ParseQuery(url.Query);
        Assert.Equal("code", query["response_type"].ToString());
        Assert.Equal(ClientId, query["client_id"].ToString());
        Assert.Equal("S256", query["code_challenge_method"].ToString());
        Assert.Contains("openid", query["scope"].ToString().Split(' '));

        var code = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(16));
        grants[code] = new Grant(query["redirect_uri"]!, query["code_challenge"]!, query["nonce"]!, subject, email, name, preferredUserName);
        var redirect = new Uri(query["redirect_uri"]!);
        return QueryHelpers.AddQueryString(redirect.PathAndQuery, new Dictionary<string, string?> { ["code"] = code, ["state"] = query["state"] });
    }

    /// <summary>The callback the provider sends the browser to when the person refuses or something fails there.</summary>
    public static string Refuse(string authorizationUrl, string error)
    {
        var query = QueryHelpers.ParseQuery(new Uri(authorizationUrl).Query);
        var redirect = new Uri(query["redirect_uri"]!);
        return QueryHelpers.AddQueryString(redirect.PathAndQuery, new Dictionary<string, string?> { ["error"] = error, ["state"] = query["state"] });
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.GetLeftPart(UriPartial.Path);
        if (path == $"{Authority}/.well-known/openid-configuration")
        {
            return Json(new Dictionary<string, object>
            {
                ["issuer"] = Authority,
                ["authorization_endpoint"] = $"{Authority}/authorize",
                ["token_endpoint"] = $"{Authority}/token",
                ["jwks_uri"] = $"{Authority}/keys",
                ["response_types_supported"] = Code,
                ["subject_types_supported"] = Public,
                ["id_token_signing_alg_values_supported"] = Rs256,
                ["token_endpoint_auth_methods_supported"] = AuthMethods,
            });
        }

        if (path == $"{Authority}/keys")
        {
            var parameters = key.ExportParameters(false);
            return Json(new
            {
                keys = new[]
                {
                    new { kty = "RSA", kid = "key-1", use = "sig", alg = "RS256", n = Base64UrlEncoder.Encode(parameters.Modulus), e = Base64UrlEncoder.Encode(parameters.Exponent) },
                },
            });
        }

        if (path == $"{Authority}/token" && request.Method == HttpMethod.Post)
        {
            return await TokenAsync(request, cancellationToken);
        }

        return new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    private async Task<HttpResponseMessage> TokenAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var form = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(ct));
        var basic = request.Headers.Authorization is { Scheme: "Basic" } header
            ? Encoding.UTF8.GetString(Convert.FromBase64String(header.Parameter!))
            : null;
        LastClientAuthentication = basic is null ? "none" : "basic";
        if (basic != $"{ClientId}:{ClientSecret}")
        {
            return Error("invalid_client");
        }

        if (form["grant_type"] != "authorization_code" || !grants.TryRemove(form["code"]!, out var grant) || form["redirect_uri"] != grant.RedirectUri
            || Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(form["code_verifier"].ToString()))) != grant.CodeChallenge)
        {
            return Error("invalid_grant");
        }

        var claims = new Dictionary<string, object> { ["sub"] = grant.Subject, ["nonce"] = NonceOverride ?? grant.Nonce };
        if (grant.Email is not null)
        {
            claims["email"] = grant.Email;
        }

        if (grant.Name is not null)
        {
            claims["name"] = grant.Name;
        }

        if (grant.PreferredUserName is not null)
        {
            claims["preferred_username"] = grant.PreferredUserName;
        }

        var idToken = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Authority,
            Audience = ClientId,
            Claims = claims,
            IssuedAt = DateTime.UtcNow,
            Expires = DateTime.UtcNow.AddMinutes(5),
            SigningCredentials = new SigningCredentials(new RsaSecurityKey(key) { KeyId = "key-1" }, SecurityAlgorithms.RsaSha256),
        });
        return Json(new { access_token = "access", token_type = "Bearer", expires_in = 300, id_token = idToken });
    }

    private static HttpResponseMessage Json(object body) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json"),
    };

    private static HttpResponseMessage Error(string error) => new(HttpStatusCode.BadRequest)
    {
        Content = new StringContent(JsonSerializer.Serialize(new { error }), Encoding.UTF8, "application/json"),
    };

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            key.Dispose();
        }

        base.Dispose(disposing);
    }

    private sealed record Grant(string RedirectUri, string CodeChallenge, string Nonce, string Subject, string? Email, string? Name, string? PreferredUserName);
}
