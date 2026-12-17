namespace IdentityServer.Host.Services;

public interface IIdentityEmailEventPublisher
{
    Task PublishAsync<T>(T message, CancellationToken cancellationToken = default)
        where T : class;
}
