using Gateway.Api.Data.Entities;
using Gateway.Api.Services.Subscriptions;

namespace Gateway.Tests.Unit.Subscriptions;

[Trait("Category", "Unit")]
public sealed class SubscriptionKeyStoreTests
{
    [Fact]
    public void Replace_IndexesEveryActiveKeyHash()
    {
        var apiId = Guid.NewGuid();
        var expiresAt = DateTimeOffset.UtcNow.AddDays(30);
        var subscription = Subscription(SubscriptionStatus.Active, expiresAt, [apiId], Key("primary"), Key("secondary"));
        var store = new SubscriptionKeyStore();

        store.Replace([subscription]);

        Assert.Equal(2, store.Count);
        Assert.True(store.TryGet(SubscriptionKeyHasher.Hash("primary"), out var entry));
        Assert.Equal(subscription.Id, entry.SubscriptionId);
        Assert.Equal(SubscriptionStatus.Active, entry.Status);
        Assert.Equal(expiresAt, entry.ExpiresAt);
        Assert.Contains(apiId, entry.ApiIds);
        Assert.True(store.TryGet(SubscriptionKeyHasher.Hash("secondary"), out _));
    }

    [Fact]
    public void Replace_SkipsRevokedKeys()
    {
        var store = new SubscriptionKeyStore();

        store.Replace([Subscription(SubscriptionStatus.Active, null, [], Key("live"), Key("old", revoked: true))]);

        Assert.True(store.TryGet(SubscriptionKeyHasher.Hash("live"), out _));
        Assert.False(store.TryGet(SubscriptionKeyHasher.Hash("old"), out _));
    }

    [Fact]
    public void Replace_KeepsSuspendedSubscriptionsSoTheMiddlewareCanRejectThem()
    {
        var store = new SubscriptionKeyStore();

        store.Replace([Subscription(SubscriptionStatus.Suspended, null, [], Key("paused"))]);

        Assert.True(store.TryGet(SubscriptionKeyHasher.Hash("paused"), out var entry));
        Assert.Equal(SubscriptionStatus.Suspended, entry.Status);
    }

    [Fact]
    public void Replace_DropsKeysThatAreNoLongerInTheSnapshot()
    {
        var store = new SubscriptionKeyStore();
        store.Replace([Subscription(SubscriptionStatus.Active, null, [], Key("first"))]);

        store.Replace([Subscription(SubscriptionStatus.Active, null, [], Key("second"))]);

        Assert.False(store.TryGet(SubscriptionKeyHasher.Hash("first"), out _));
        Assert.True(store.TryGet(SubscriptionKeyHasher.Hash("second"), out _));
        Assert.Equal(1, store.Count);
    }

    private static GatewaySubscription Subscription(
        SubscriptionStatus status,
        DateTimeOffset? expiresAt,
        Guid[] apiIds,
        params GatewaySubscriptionKey[] keys)
    {
        var id = Guid.NewGuid();
        return new GatewaySubscription
        {
            Id = id,
            Name = "Test caller",
            Status = status,
            ExpiresAt = expiresAt,
            Apis = apiIds.Select(apiId => new GatewaySubscriptionApi { SubscriptionId = id, ApiId = apiId }).ToList(),
            Keys = keys.ToList()
        };
    }

    private static GatewaySubscriptionKey Key(string key, bool revoked = false) => new()
    {
        Id = Guid.NewGuid(),
        KeyHash = SubscriptionKeyHasher.Hash(key),
        KeyHint = SubscriptionKeyHasher.Hint(key),
        RevokedAt = revoked ? DateTimeOffset.UtcNow : null
    };
}
