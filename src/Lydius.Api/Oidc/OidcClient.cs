using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Lydius.Data.Entities;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Lydius.Api.Oidc;

/// <summary>What Lydius takes from a provider's ID token.</summary>
internal sealed record OidcIdentity(string Subject, string? Email, string? Name, string? PreferredUserName);

/// <summary>Why talking to a provider failed; the message is for the log, never for the browser.</summary>
internal sealed class OidcException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// The relying party's side of the authorization code flow with PKCE (ADR 0051): the provider's discovery document and
/// keys (cached per authority, refreshed as the provider rotates keys), the authorization URL, the code exchange and the
/// ID token's validation. Written against <c>Microsoft.IdentityModel</c> rather than the ASP.NET Core OpenID Connect
/// handler, whose schemes are fixed at startup: providers here come and go in the settings.
/// </summary>
internal sealed class OidcClient(IHttpClientFactory httpClientFactory)
{
    public const string HttpClientName = "oidc";

    private static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(2);

    private readonly ConcurrentDictionary<string, ConfigurationManager<OpenIdConnectConfiguration>> configurations = new(StringComparer.Ordinal);

    /// <summary>The provider's discovery document; throws <see cref="OidcException"/> when it cannot be read.</summary>
    public async Task<OpenIdConnectConfiguration> GetConfigurationAsync(string authority, CancellationToken ct)
    {
        try
        {
            return await Manager(authority).GetConfigurationAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // A failed read is not cached for long: the next request tries again.
            configurations.TryRemove(authority, out _);
            throw new OidcException($"Could not read the discovery document of {authority}: {ex.GetBaseException().Message}", ex);
        }
    }

    public static string DiscoveryUrl(string authority) => authority.TrimEnd('/') + "/.well-known/openid-configuration";

    /// <summary>A random value for <c>state</c>, <c>nonce</c> and the PKCE verifier.</summary>
    public static string RandomValue() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));

    public static string CodeChallenge(string verifier) => Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

    public static string AuthorizationUrl(
        OpenIdConnectConfiguration configuration, OidcProvider provider, string redirectUri, string state, string nonce, string codeVerifier)
    {
        if (string.IsNullOrEmpty(configuration.AuthorizationEndpoint))
        {
            throw new OidcException($"{provider.Authority} has no authorization endpoint.");
        }

        var query = new Dictionary<string, string?>
        {
            ["response_type"] = "code",
            ["client_id"] = provider.ClientId,
            ["redirect_uri"] = redirectUri,
            ["scope"] = provider.Scopes,
            ["state"] = state,
            ["nonce"] = nonce,
            ["code_challenge"] = CodeChallenge(codeVerifier),
            ["code_challenge_method"] = "S256",
        };
        return Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(configuration.AuthorizationEndpoint, query);
    }

    /// <summary>Exchanges the code for tokens and returns who the validated ID token is about.</summary>
    public async Task<OidcIdentity> RedeemAsync(
        OidcProvider provider, string? clientSecret, string code, string redirectUri, string codeVerifier, string nonce, CancellationToken ct)
    {
        var configuration = await GetConfigurationAsync(provider.Authority, ct);
        var idToken = await ExchangeCodeAsync(configuration, provider, clientSecret, code, redirectUri, codeVerifier, ct);

        var result = await ValidateAsync(idToken, configuration, provider);
        if (result.Exception is SecurityTokenSignatureKeyNotFoundException)
        {
            // The provider rotated its keys since they were cached.
            Manager(provider.Authority).RequestRefresh();
            configuration = await GetConfigurationAsync(provider.Authority, ct);
            result = await ValidateAsync(idToken, configuration, provider);
        }

        if (!result.IsValid)
        {
            throw new OidcException($"The ID token from {provider.Authority} is not valid: {result.Exception?.Message}", result.Exception);
        }

        var token = (JsonWebToken)result.SecurityToken;
        if (!token.TryGetPayloadValue<string>("nonce", out var tokenNonce) || !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(tokenNonce), Encoding.UTF8.GetBytes(nonce)))
        {
            throw new OidcException($"The ID token from {provider.Authority} does not carry the nonce Lydius sent.");
        }

        // With several audiences, the authorized party must be this client (OpenID Connect Core 3.1.3.7).
        if (token.Audiences.Count() > 1 && (!token.TryGetPayloadValue<string>("azp", out var azp) || azp != provider.ClientId))
        {
            throw new OidcException($"The ID token from {provider.Authority} was issued to another client.");
        }

        var subject = token.Subject;
        if (string.IsNullOrEmpty(subject) || subject.Length > UserExternalLogin.MaxSubjectLength)
        {
            throw new OidcException($"The ID token from {provider.Authority} has no usable subject.");
        }

        return new OidcIdentity(subject, Claim(token, "email"), Claim(token, "name"), Claim(token, "preferred_username"));
    }

    private static string? Claim(JsonWebToken token, string name) =>
        token.TryGetPayloadValue<string>(name, out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

    private static Task<TokenValidationResult> ValidateAsync(string idToken, OpenIdConnectConfiguration configuration, OidcProvider provider) =>
        new JsonWebTokenHandler().ValidateTokenAsync(idToken, new TokenValidationParameters
        {
            ValidIssuer = configuration.Issuer,
            ValidAudience = provider.ClientId,
            IssuerSigningKeys = configuration.SigningKeys,
            ValidateIssuerSigningKey = true,
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidateLifetime = true,
            ClockSkew = ClockSkew,
        });

    private async Task<string> ExchangeCodeAsync(
        OpenIdConnectConfiguration configuration, OidcProvider provider, string? clientSecret, string code, string redirectUri, string codeVerifier, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(configuration.TokenEndpoint))
        {
            throw new OidcException($"{provider.Authority} has no token endpoint.");
        }

        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = redirectUri,
            ["code_verifier"] = codeVerifier,
            ["client_id"] = provider.ClientId,
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, configuration.TokenEndpoint);
        if (clientSecret is not null)
        {
            // client_secret_basic is the default every provider must support, unless it lists only client_secret_post.
            var methods = configuration.TokenEndpointAuthMethodsSupported;
            if (methods.Count > 0 && !methods.Contains("client_secret_basic") && methods.Contains("client_secret_post"))
            {
                form["client_secret"] = clientSecret;
            }
            else
            {
                var credentials = $"{Uri.EscapeDataString(provider.ClientId)}:{Uri.EscapeDataString(clientSecret)}";
                request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(credentials)));
            }
        }

        request.Content = new FormUrlEncodedContent(form);
        using var client = httpClientFactory.CreateClient(HttpClientName);
        using var response = await client.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            throw new OidcException($"{provider.Authority} refused the authorization code ({(int)response.StatusCode}): {Truncate(body)}");
        }

        try
        {
            using var json = JsonDocument.Parse(body);
            return json.RootElement.TryGetProperty("id_token", out var idToken) && idToken.ValueKind == JsonValueKind.String
                ? idToken.GetString()!
                : throw new OidcException($"{provider.Authority} answered the code exchange without an ID token.");
        }
        catch (JsonException ex)
        {
            throw new OidcException($"{provider.Authority} answered the code exchange with something other than JSON.", ex);
        }
    }

    private ConfigurationManager<OpenIdConnectConfiguration> Manager(string authority) =>
        configurations.GetOrAdd(authority, key => new ConfigurationManager<OpenIdConnectConfiguration>(
            DiscoveryUrl(key),
            new OpenIdConnectConfigurationRetriever(),
            new FactoryDocumentRetriever(httpClientFactory, RequireHttps: new Uri(key).Scheme == Uri.UriSchemeHttps)));

    private static string Truncate(string text) => text.Length <= 300 ? text : text[..300] + "…";

    /// <summary>Reads documents with a fresh client from the factory, so cached managers never hold on to a handler.</summary>
    private sealed record FactoryDocumentRetriever(IHttpClientFactory Factory, bool RequireHttps) : IDocumentRetriever
    {
        public async Task<string> GetDocumentAsync(string address, CancellationToken cancel)
        {
            // An https authority's documents (keys included) must come over https too.
            if (RequireHttps && !address.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                throw new OidcException($"{address} is not an https address.");
            }

            using var client = Factory.CreateClient(HttpClientName);
            using var response = await client.GetAsync(address, cancel);
            var body = await response.Content.ReadAsStringAsync(cancel);
            return response.IsSuccessStatusCode
                ? body
                : throw new OidcException($"{address} answered {(int)response.StatusCode}.");
        }
    }
}
