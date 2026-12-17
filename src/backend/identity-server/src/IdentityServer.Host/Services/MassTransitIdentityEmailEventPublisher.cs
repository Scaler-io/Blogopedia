using Blogopedia.Observability;
using MassTransit;

namespace IdentityServer.Host.Services;

public sealed class MassTransitIdentityEmailEventPublisher(
    IPublishEndpoint publishEndpoint,
    Serilog.ILogger logger) : IIdentityEmailEventPublisher
{
    public async Task PublishAsync<T>(T message, CancellationToken cancellationToken = default)
        where T : class
    {
        logger.Here().MethodEntered();
        try
        {
            await publishEndpoint.Publish(message, cancellationToken);
            logger.Here().Information("Published {EventName}", typeof(T).Name);
        }
        catch (Exception ex)
        {
            logger.Here().Error(ex, "Failed to publish {EventName}", typeof(T).Name);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}
