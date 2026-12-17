using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Events;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NotificationService.Application.Abstractions;
using NotificationService.Application.Options;
using NotificationService.Application.Services;
using NotificationService.Domain.Enums;
using NotificationService.Infrastructure.Persistence;
using Serilog;

namespace NotificationService.Tests;

public sealed class NotificationEmailProcessorTests
{
    [Fact]
    public void Renderer_ReplacesPlaceholders()
    {
        var renderer = new EmailTemplateRenderer(Log.Logger);
        var html = renderer.Render(
            "Hello [displayName], code [code]",
            """[{"Key":"[displayName]","Value":"Ada"},{"Key":"[code]","Value":"123456"}]""");

        Assert.Equal("Hello Ada, code 123456", html);
    }

    [Fact]
    public async Task Handle_IgnoresDuplicateEventId()
    {
        var harness = CreateHarness(new RecordingEmailSender());
        var message = TwoFactorEvent();

        await harness.Processor.HandleAsync(message);
        await harness.Processor.HandleAsync(message);

        Assert.Single(harness.History.All());
        Assert.Single(harness.Sender.Sent);
    }

    [Fact]
    public async Task Handle_SuccessfulSendMarksHistorySent()
    {
        var harness = CreateHarness(new RecordingEmailSender());

        await harness.Processor.HandleAsync(TwoFactorEvent());

        var history = Assert.Single(harness.History.All());
        Assert.Equal(NotificationHistoryStatuses.Sent, history.Status);
        Assert.NotNull(history.SentAt);
        Assert.Contains("123456", harness.Sender.Sent[0].HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_FailedSendStaysUnsentThenRetryMarksSent()
    {
        var sender = new RecordingEmailSender { FailNext = true };
        var harness = CreateHarness(sender, retryDelaySeconds: 0);

        await harness.Processor.HandleAsync(TwoFactorEvent());
        var failed = Assert.Single(harness.History.All());
        Assert.Equal(NotificationHistoryStatuses.Failed, failed.Status);
        Assert.Empty(sender.Sent);

        await harness.Processor.RetryDueAsync();
        var sent = Assert.Single(harness.History.All());
        Assert.Equal(NotificationHistoryStatuses.Sent, sent.Status);
        Assert.Single(sender.Sent);
    }

    [Fact]
    public async Task Retry_MovesRowToDeadAfterMaxAttempts()
    {
        var sender = new RecordingEmailSender { AlwaysFail = true };
        var harness = CreateHarness(sender, maxAttempts: 2, retryDelaySeconds: 0);

        await harness.Processor.HandleAsync(TwoFactorEvent());
        await harness.Processor.RetryDueAsync();

        var history = Assert.Single(harness.History.All());
        Assert.Equal(NotificationHistoryStatuses.Dead, history.Status);
        Assert.Equal(2, history.AttemptCount);
    }

    private static Harness CreateHarness(
        RecordingEmailSender sender,
        int maxAttempts = 8,
        int retryDelaySeconds = 30)
    {
        var history = new InMemoryNotificationHistoryStore();
        var templates = new InMemoryEmailTemplateStore(
            Options.Create(new AzureStorageOptions()),
            new TestHostEnvironment());
        templates.Set(EmailTemplateNames.AdminTwoFactor, "Hello [displayName], code [code], expires [expiresInMinutes]");
        templates.Set(EmailTemplateNames.AdminPasswordReset, "Hello [displayName], reset [resetUrl]");

        var processor = new NotificationEmailProcessor(
            history,
            templates,
            new EmailTemplateRenderer(Log.Logger),
            sender,
            Options.Create(new NotificationRetryOptions
            {
                MaxAttempts = maxAttempts,
                RetryDelaySeconds = retryDelaySeconds
            }),
            Log.Logger);

        return new Harness(processor, history, sender);
    }

    private static AdminTwoFactorCodeIssued TwoFactorEvent() =>
        new()
        {
            EventId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
            OccurredAt = DateTimeOffset.UtcNow,
            CorrelationId = "corr-1",
            AccountId = "admin-1",
            Tenant = Tenants.Admin,
            Email = "admin@blogopedia.dev",
            DisplayName = "Blogopedia Admin",
            Code = "123456",
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5)
        };

    private sealed record Harness(
        NotificationEmailProcessor Processor,
        InMemoryNotificationHistoryStore History,
        RecordingEmailSender Sender);

    private sealed class RecordingEmailSender : IEmailSender
    {
        public List<EmailMessage> Sent { get; } = [];

        public bool FailNext { get; set; }

        public bool AlwaysFail { get; set; }

        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            if (AlwaysFail || FailNext)
            {
                FailNext = false;
                throw new InvalidOperationException("SMTP unavailable");
            }

            Sent.Add(message);
            return Task.CompletedTask;
        }
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "NotificationService.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
