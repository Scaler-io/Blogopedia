using Blogopedia.Contracts.Events;
using Blogopedia.Observability;
using MassTransit;
using NotificationService.Application.Services;

namespace NotificationService.Infrastructure.Messaging;

public sealed class AdminTwoFactorCodeIssuedConsumer(
    NotificationEmailProcessor processor,
    Serilog.ILogger logger) : IConsumer<AdminTwoFactorCodeIssued>
{
    public async Task Consume(ConsumeContext<AdminTwoFactorCodeIssued> context)
    {
        logger.Here().MethodEntered();
        try
        {
            logger.Here().Information(
                "Consuming {EventName} {EventId} for account {AccountId}",
                nameof(AdminTwoFactorCodeIssued),
                context.Message.EventId,
                context.Message.AccountId);
            await processor.HandleAsync(context.Message, context.CancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}
