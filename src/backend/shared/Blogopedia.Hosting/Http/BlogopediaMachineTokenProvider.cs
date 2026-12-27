using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Blogopedia.Observability;
using Microsoft.Extensions.Caching.Memory;
using Serilog;

namespace Blogopedia.Hosting;

public sealed class BlogopediaMachineTokenProvider(
    IHttpClientFactory httpClientFactory,
    IMemoryCache cache,
    BlogopediaClientCredentialsOptions options,
    ILogger logger) : IBlogopediaMachineTokenProvider
{
    public const string TokenClientName = "Blogopedia.IdentityServer.Token";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<string> GetAccessTokenAsync(
        IReadOnlyList<string> scopes,
        CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var cacheKey = CacheKey(scopes);
            if (cache.TryGetValue(cacheKey, out string? cached) && !string.IsNullOrEmpty(cached))
            {
                return cached;
            }

            await _gate.WaitAsync(cancellationToken);
            try
            {
                if (cache.TryGetValue(cacheKey, out cached) && !string.IsNullOrEmpty(cached))
                {
                    return cached;
                }

                var token = await RequestTokenAsync(scopes, cancellationToken);
                var lifetime = TimeSpan.FromSeconds(Math.Max(1, token.ExpiresIn - Math.Max(0, options.RefreshSkewSeconds)));
                cache.Set(cacheKey, token.AccessToken, lifetime);
                logger.Here().Information("Cached a machine access token for {ClientId}", options.ClientId);
                return token.AccessToken;
            }
            finally
            {
                _gate.Release();
            }
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private async Task<TokenResponse> RequestTokenAsync(IReadOnlyList<string> scopes, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            return await RequestTokenCoreAsync(scopes, cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private async Task<TokenResponse> RequestTokenCoreAsync(IReadOnlyList<string> scopes, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.ClientId) || string.IsNullOrWhiteSpace(options.ClientSecret))
        {
            throw new InvalidOperationException("Blogopedia client-credentials client id and secret must be configured.");
        }

        var client = httpClientFactory.CreateClient(TokenClientName);
        using var request = new HttpRequestMessage(HttpMethod.Post, TokenEndpoint(options.Authority))
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = options.ClientId,
                ["client_secret"] = options.ClientSecret,
                ["scope"] = string.Join(' ', scopes)
            })
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var response = await client.SendAsync(request, cancellationToken);
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            logger.Here().Warning(
                "Identity Server rejected a client-credentials token request for {ClientId} with {StatusCode}",
                options.ClientId,
                (int)response.StatusCode);
            throw new InvalidOperationException("Identity Server did not issue a machine access token.");
        }

        var token = JsonSerializer.Deserialize<TokenResponse>(payload, JsonOptions);
        if (token is null || string.IsNullOrWhiteSpace(token.AccessToken))
        {
            throw new InvalidOperationException("Identity Server returned an empty machine access token.");
        }

        return token;
    }

    private static string CacheKey(IReadOnlyList<string> scopes) =>
        "blogopedia:machine-token:" + string.Join(' ', scopes.Order(StringComparer.Ordinal));

    private static Uri TokenEndpoint(string authority) =>
        new(authority.TrimEnd('/') + "/connect/token", UriKind.Absolute);

    private sealed class TokenResponse
    {
        [JsonPropertyName("access_token")]
        public string AccessToken { get; set; } = string.Empty;

        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; set; } = 3600;
    }
}
