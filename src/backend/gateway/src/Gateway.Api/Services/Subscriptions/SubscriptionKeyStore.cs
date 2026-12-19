using System.Collections.Frozen;
using Gateway.Api.Data.Entities;

namespace Gateway.Api.Services.Subscriptions;

public sealed class SubscriptionKeyStore
{
    private FrozenDictionary<string, SubscriptionKeyEntry> _entries = FrozenDictionary<string, SubscriptionKeyEntry>.Empty;

    public int Count => Volatile.Read(ref _entries).Count;

    public bool TryGet(string keyHash, out SubscriptionKeyEntry entry) =>
        Volatile.Read(ref _entries).TryGetValue(keyHash, out entry!);

    public void Replace(IEnumerable<GatewaySubscription> subscriptions)
    {
        var entries = new Dictionary<string, SubscriptionKeyEntry>(StringComparer.Ordinal);
        foreach (var subscription in subscriptions)
        {
            var entry = new SubscriptionKeyEntry(
                subscription.Id,
                subscription.Status,
                subscription.ExpiresAt,
                subscription.Apis.Select(link => link.ApiId).ToFrozenSet());

            foreach (var key in subscription.Keys.Where(key => key.RevokedAt is null))
            {
                entries[key.KeyHash] = entry;
            }
        }

        Volatile.Write(ref _entries, entries.ToFrozenDictionary(StringComparer.Ordinal));
    }
}
