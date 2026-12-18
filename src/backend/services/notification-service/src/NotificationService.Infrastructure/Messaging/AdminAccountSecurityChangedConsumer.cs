using Blogopedia.Contracts.Events;
using Blogopedia.Observability;
using MassTransit;
using NotificationService.Application.Services;

namespace NotificationService.Infrastructure.Messaging;

public sealed class AdminAccountSecurityChangedConsumer(
    NotificationEmailProcessor processor,
    Serilog.ILogger logger) : IConsumer<AdminAccountSecurityChanged>
{
    public async Task Consume(ConsumeContext<AdminAccountSecurityChanged> context)
    {
        logger.Here().MethodEntered();
        try
        {
            logger.Here().Information(
                "Consuming {EventName} {EventId} for account {AccountId} change {Change}",
                nameof(AdminAccountSecurityChanged),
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
