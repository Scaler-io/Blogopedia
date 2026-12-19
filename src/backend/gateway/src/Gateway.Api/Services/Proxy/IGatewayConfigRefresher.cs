namespace Gateway.Api.Services.Proxy;

public interface IGatewayConfigRefresher
{
    Task RefreshAsync(CancellationToken cancellationToken);
}
