using Blogopedia.Hosting;
using Gateway.Api.Contracts.V1.Subscriptions;
using Gateway.Api.Data.Entities;

namespace Gateway.Api.OpenApi.Examples.V1.Subscriptions;

public sealed class SubscriptionResponseExample : IOpenApiExample<SubscriptionResponse>
{
    public SubscriptionResponse GetExample() => new()
    {
        Id = ExampleIds.Subscription,
        Name = "Mobile app",
        Owner = "Mobile team",
        ContactEmail = "mobile@blogopedia.dev",
        Status = SubscriptionStatus.Active,
        Apis = [new SubscriptionApiResponse { ApiId = ExampleIds.Api, Name = "Content API", Slug = "content" }],
        Keys =
        [
            new SubscriptionKeyResponse { Slot = SubscriptionKeySlot.Primary, KeyHint = "x7Qa", CreatedAt = ExampleIds.Timestamp },
            new SubscriptionKeyResponse { Slot = SubscriptionKeySlot.Secondary, KeyHint = "M2pd", CreatedAt = ExampleIds.Timestamp }
        ],
        ConfigVersion = 43,
        CreatedAt = ExampleIds.Timestamp,
        CreatedBy = "Blogopedia Gateway Admin",
        UpdatedAt = ExampleIds.Timestamp,
        UpdatedBy = "Blogopedia Gateway Admin"
    };
}
