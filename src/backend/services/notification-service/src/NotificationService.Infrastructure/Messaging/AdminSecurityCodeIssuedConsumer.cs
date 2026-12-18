using Blogopedia.Contracts.Events;
using Blogopedia.Observability;
using MassTransit;
using NotificationService.Application.Services;

namespace NotificationService.Infrastructure.Messaging;

public sealed class AdminSecurityCodeIssuedConsumer(
    NotificationEmailProcessor processor,
    Serilog.ILogger logger) : IConsumer<AdminSecurityCodeIssued>
{
    public async Task Consume(ConsumeContext<AdminSecurityCodeIssued> context)
    {
        logger.Here().MethodEntered();
        try
        {
            logger.Here().Information(
                "Consuming {EventName} {EventId} for account {AccountId} purpose {Purpose} channel {Channel}",
                nameof(AdminSecurityCodeIssued),
                context.Message.EventId,
                context.Message.AccountId,
                context.Message.Purpose,
                context.Message.Channel);
            await processor.HandleAsync(context.Message, context.CancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}
