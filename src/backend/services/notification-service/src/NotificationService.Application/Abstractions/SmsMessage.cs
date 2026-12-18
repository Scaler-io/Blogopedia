namespace NotificationService.Application.Abstractions;

public sealed class SmsMessage
{
    public string To { get; init; } = string.Empty;

    public string Body { get; init; } = string.Empty;
}
