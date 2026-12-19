using Blogopedia.Hosting;
using Gateway.Api.Contracts.V1.Subscriptions;

namespace Gateway.Api.OpenApi.Examples.V1.Subscriptions;

public sealed class SubscriptionRequestExample : IOpenApiExample<SubscriptionRequest>
{
    public SubscriptionRequest GetExample() => new()
    {
        Name = "Mobile app",
        Owner = "Mobile team",
        ContactEmail = "mobile@blogopedia.dev",
        Description = "Key for the Blogopedia mobile client.",
        ApiIds = [ExampleIds.Api]
    };
}
