using Blogopedia.Contracts.Events;
using Blogopedia.Observability;
using MassTransit;
using NotificationService.Application.Services;

namespace NotificationService.Infrastructure.Messaging;

public sealed class UserAccountSecurityChangedConsumer(
    NotificationEmailProcessor processor,
    Serilog.ILogger logger) : IConsumer<UserAccountSecurityChanged>
{
    public async Task Consume(ConsumeContext<UserAccountSecurityChanged> context)
    {
        logger.Here().MethodEntered();
        try
        {
            logger.Here().Information(
                "Consuming {EventName} {EventId} for account {AccountId} change {Change}",
                nameof(UserAccountSecurityChanged),
                context.Message.EventId,
                context.Message.AccountId,
                context.Message.Change);
            await processor.HandleAsync(context.Message, context.CancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}
