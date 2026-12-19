namespace Gateway.Api.Services.Proxy;

public interface IProxyConfigValidator
{
    Task<IReadOnlyList<string>> ValidateAsync(ProxyConfigSnapshot snapshot, CancellationToken cancellationToken);
}
