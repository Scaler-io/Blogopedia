using Blogopedia.Hosting;
using Gateway.Api.Contracts.V1.Subscriptions;

namespace Gateway.Api.OpenApi.Examples.V1.Subscriptions;

public sealed class SubscriptionCreatedResponseExample : IOpenApiExample<SubscriptionCreatedResponse>
{
    public SubscriptionCreatedResponse GetExample() => new()
    {
        Subscription = new SubscriptionResponseExample().GetExample(),
        PrimaryKey = "bgk_example-primary-key-shown-once-x7Qa",
        SecondaryKey = "bgk_example-secondary-key-shown-once-M2pd"
    };
}
