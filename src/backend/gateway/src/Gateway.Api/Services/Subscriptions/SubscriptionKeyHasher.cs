using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Gateway.Api.Services.Subscriptions;

public static class SubscriptionKeyHasher
{
    public const string KeyPrefix = "bgk_";
    public const int HintLength = 4;

    public static string Generate() => KeyPrefix + Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    public static string Hash(string key) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)));

    public static string Hint(string key) => key.Length <= HintLength ? key : key[^HintLength..];
}
