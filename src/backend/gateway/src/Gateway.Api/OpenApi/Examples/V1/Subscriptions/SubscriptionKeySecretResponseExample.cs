using Blogopedia.Hosting;
using Gateway.Api.Contracts.V1.Subscriptions;
using Gateway.Api.Data.Entities;

namespace Gateway.Api.OpenApi.Examples.V1.Subscriptions;

public sealed class SubscriptionKeySecretResponseExample : IOpenApiExample<SubscriptionKeySecretResponse>
{
    public SubscriptionKeySecretResponse GetExample() => new()
    {
        SubscriptionId = ExampleIds.Subscription,
        Slot = SubscriptionKeySlot.Secondary,
        Key = "bgk_example-regenerated-key-shown-once-Rk9z",
        KeyHint = "Rk9z"
    };
}
