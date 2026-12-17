namespace NotificationService.Application.Options;

public sealed class NotificationRetryOptions
{
    public const string SectionName = "NotificationRetry";

    public int ProcessIntervalSeconds { get; set; } = 15;

    public int MaxAttempts { get; set; } = 8;

    public int RetryDelaySeconds { get; set; } = 30;
}
