using Blogopedia.Observability;
using NotificationService.Application.Abstractions;

namespace NotificationService.Infrastructure.Sms;

public sealed class DevelopmentLoggingSmsSender(Serilog.ILogger logger) : ISmsSender
{
    public Task SendAsync(SmsMessage message, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            logger.Here().Information(
                "Development SMS sender recorded message to {RecipientPhone}: {SmsBody}",
                MaskPhone(message.To),
                message.Body);
            return Task.CompletedTask;
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private static string MaskPhone(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone) || phone.Length <= 5)
        {
            return "***";
        }

        return $"{phone[..Math.Min(3, phone.Length - 3)]}***{phone[^3..]}";
    }
}
