using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Http;
using Gateway.Api.Data.Entities;
using Gateway.Api.Errors.Subscriptions;
using Gateway.Api.Services.Subscriptions;
using Yarp.ReverseProxy.Model;

namespace Gateway.Api.Services.Proxy;

public sealed class SubscriptionKeyMiddleware(RequestDelegate next, SubscriptionKeyStore keyStore, TimeProvider timeProvider)
{
    public const string SubscriptionIdItem = "Gateway.SubscriptionId";

    public Task InvokeAsync(HttpContext context)
    {
        var metadata = context.GetEndpoint()?.Metadata.GetMetadata<RouteModel>()?.Config.Metadata;
        if (metadata is null
            || !metadata.TryGetValue(GatewayRouteMetadata.SubscriptionRequired, out var required)
            || !bool.TryParse(required, out var isRequired)
            || !isRequired)
        {
            return next(context);
        }

        var key = context.Request.Headers[HeaderNames.SubscriptionKey].ToString();
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ApiException(SubscriptionErrors.KeyMissing());
        }

        if (!keyStore.TryGet(SubscriptionKeyHasher.Hash(key.Trim()), out var entry))
        {
            throw new ApiException(SubscriptionErrors.KeyInvalid());
        }

        if (!IsAuthorized(entry, metadata))
        {
            throw new ApiException(SubscriptionErrors.NotAuthorized());
        }

        context.Items[SubscriptionIdItem] = entry.SubscriptionId;
        return next(context);
    }

    private bool IsAuthorized(SubscriptionKeyEntry entry, IReadOnlyDictionary<string, string> metadata) =>
        entry.Status == SubscriptionStatus.Active
        && (entry.ExpiresAt is null || entry.ExpiresAt > timeProvider.GetUtcNow())
        && metadata.TryGetValue(GatewayRouteMetadata.ApiId, out var apiIdValue)
        && Guid.TryParse(apiIdValue, out var apiId)
        && entry.ApiIds.Contains(apiId);
}
