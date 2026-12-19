using Blogopedia.Hosting;
using Gateway.Api.Contracts.V1.Config;

namespace Gateway.Api.OpenApi.Examples.V1.Config;

public sealed class ConfigStatusResponseExample : IOpenApiExample<ConfigStatusResponse>
{
    public ConfigStatusResponse GetExample() => new()
    {
        StoredVersion = 43,
        LoadedVersion = 43,
        InSync = true,
        LastRefreshAt = ExampleIds.Timestamp,
        LastAttemptAt = ExampleIds.Timestamp,
        ApiCount = 3,
        RouteCount = 27,
        ClusterCount = 3,
        SubscriptionCount = 2,
        LiveRouteCount = 25,
        LiveClusterCount = 3
    };
}
