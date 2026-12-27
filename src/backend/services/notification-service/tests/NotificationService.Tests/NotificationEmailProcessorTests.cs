using System.Net;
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
using NotificationService.Infrastructure.Sms;
using Serilog;

namespace NotificationService.Tests;

[Trait("Category", "Unit")]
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
        var harness = CreateHarness();
        var message = TwoFactorEvent();

        await harness.Processor.HandleAsync(message);
        await harness.Processor.HandleAsync(message);

        Assert.Single(harness.History.All());
        Assert.Single(harness.EmailSender.Sent);
    }

    [Fact]
    public async Task Handle_SuccessfulSendMarksHistorySent()
    {
        var harness = CreateHarness();

        await harness.Processor.HandleAsync(TwoFactorEvent());

        var history = Assert.Single(harness.History.All());
        Assert.Equal(NotificationHistoryStatuses.Sent, history.Status);
        Assert.Equal(NotificationChannels.Email, history.Channel);
        Assert.NotNull(history.SentAt);
        Assert.Contains("123456", harness.EmailSender.Sent[0].HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_FailedSendStaysUnsentThenRetryMarksSent()
    {
        var sender = new RecordingEmailSender { FailNext = true };
        var harness = CreateHarness(emailSender: sender, retryDelaySeconds: 0);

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
        var harness = CreateHarness(emailSender: sender, maxAttempts: 2, retryDelaySeconds: 0);

        await harness.Processor.HandleAsync(TwoFactorEvent());
        await harness.Processor.RetryDueAsync();

        var history = Assert.Single(harness.History.All());
        Assert.Equal(NotificationHistoryStatuses.Dead, history.Status);
        Assert.Equal(2, history.AttemptCount);
    }

    [Fact]
    public async Task Handle_UserEmailConfirmationRequested_SendsConfirmationLink()
    {
        var harness = CreateHarness();

        await harness.Processor.HandleAsync(new UserEmailConfirmationRequested
        {
            EventId = Guid.NewGuid(),
            OccurredAt = DateTimeOffset.UtcNow,
            CorrelationId = "corr-user-confirm",
            AccountId = "user-1",
            Tenant = Tenants.User,
            Email = "reader@blogopedia.dev",
            DisplayName = "Ada Reader",
            ConfirmationUrl = "http://localhost:5100/user/account/confirm-email?userId=user-1&token=abc",
            ExpiresAt = DateTimeOffset.UtcNow.AddHours(24)
        });

        var history = Assert.Single(harness.History.All());
        Assert.Equal(NotificationHistoryStatuses.Sent, history.Status);
        var sent = Assert.Single(harness.EmailSender.Sent);
        Assert.Equal("reader@blogopedia.dev", sent.To);
        Assert.Contains("Ada Reader", sent.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("http://localhost:5100/user/account/confirm-email?userId=user-1&token=abc", sent.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_UserPasswordResetRequested_SendsResetLink()
    {
        var harness = CreateHarness();

        await harness.Processor.HandleAsync(new UserPasswordResetRequested
        {
            EventId = Guid.NewGuid(),
            OccurredAt = DateTimeOffset.UtcNow,
            CorrelationId = "corr-user-reset",
            AccountId = "user-1",
            Tenant = Tenants.User,
            Email = "reader@blogopedia.dev",
            DisplayName = "Ada Reader",
            ResetUrl = "http://localhost:5100/user/account/reset-password?userId=user-1&token=xyz",
            ExpiresAt = DateTimeOffset.UtcNow.AddHours(24)
        });

        var history = Assert.Single(harness.History.All());
        Assert.Equal(NotificationHistoryStatuses.Sent, history.Status);
        var sent = Assert.Single(harness.EmailSender.Sent);
        Assert.Contains("Ada Reader", sent.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("http://localhost:5100/user/account/reset-password?userId=user-1&token=xyz", sent.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_UserTwoFactorCodeIssued_SendsSignInCode()
    {
        var harness = CreateHarness();

        await harness.Processor.HandleAsync(new UserTwoFactorCodeIssued
        {
            EventId = Guid.NewGuid(),
            OccurredAt = DateTimeOffset.UtcNow,
            CorrelationId = "corr-user-2fa",
            AccountId = "user-1",
            Tenant = Tenants.User,
            Email = "reader@blogopedia.dev",
            DisplayName = "Ada Reader",
            Code = "246810",
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5)
        });

        var history = Assert.Single(harness.History.All());
        Assert.Equal(NotificationHistoryStatuses.Sent, history.Status);
        Assert.Equal(Tenants.User, history.Tenant);
        var sent = Assert.Single(harness.EmailSender.Sent);
        Assert.Equal("reader@blogopedia.dev", sent.To);
        Assert.Contains("246810", sent.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("Ada Reader", sent.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_UserSecurityCodeIssued_RoutesByChannelToEmailOrSms()
    {
        var harness = CreateHarness();

        await harness.Processor.HandleAsync(new UserSecurityCodeIssued
        {
            EventId = Guid.NewGuid(),
            OccurredAt = DateTimeOffset.UtcNow,
            CorrelationId = "corr-user-email",
            AccountId = "user-1",
            Tenant = Tenants.User,
            Purpose = AdminSecurityPurposes.TwoFactorToggle,
            Channel = AdminSecurityChannels.Email,
            Email = "reader@blogopedia.dev",
            DisplayName = "Ada Reader",
            Code = "135790",
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5)
        });

        await harness.Processor.HandleAsync(new UserSecurityCodeIssued
        {
            EventId = Guid.NewGuid(),
            OccurredAt = DateTimeOffset.UtcNow,
            CorrelationId = "corr-user-sms",
            AccountId = "user-1",
            Tenant = Tenants.User,
            Purpose = AdminSecurityPurposes.PhoneVerify,
            Channel = AdminSecurityChannels.Sms,
            Email = "reader@blogopedia.dev",
            PhoneNumber = "+61412345678",
            DisplayName = "Ada Reader",
            Code = "112358",
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5)
        });

        Assert.Single(harness.EmailSender.Sent);
        Assert.Contains("135790", harness.EmailSender.Sent[0].HtmlBody, StringComparison.Ordinal);
        Assert.Single(harness.SmsSender.Sent);
        Assert.Equal("+61412345678", harness.SmsSender.Sent[0].To);
        Assert.Contains("112358", harness.SmsSender.Sent[0].Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_UserAccountSecurityChanged_SendsSecurityNoticeEmail()
    {
        var harness = CreateHarness();

        await harness.Processor.HandleAsync(new UserAccountSecurityChanged
        {
            EventId = Guid.NewGuid(),
            OccurredAt = DateTimeOffset.UtcNow,
            CorrelationId = "corr-user-sec",
            AccountId = "user-1",
            Tenant = Tenants.User,
            Change = AdminSecurityChanges.TwoFactorEnabled,
            Email = "reader@blogopedia.dev",
            DisplayName = "Ada Reader"
        });

        var email = Assert.Single(harness.EmailSender.Sent);
        Assert.Equal("reader@blogopedia.dev", email.To);
        Assert.Contains("Two-factor verification was enabled", email.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_AdminSecurityCodeIssued_RoutesByChannelToEmailOrSms()
    {
        var harness = CreateHarness();

        await harness.Processor.HandleAsync(new AdminSecurityCodeIssued
        {
            EventId = Guid.NewGuid(),
            OccurredAt = DateTimeOffset.UtcNow,
            CorrelationId = "corr-email",
            AccountId = "admin-1",
            Tenant = Tenants.Admin,
            Purpose = AdminSecurityPurposes.PasswordChange,
            Channel = AdminSecurityChannels.Email,
            Email = "admin@blogopedia.dev",
            DisplayName = "Blogopedia Admin",
            Code = "654321",
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5)
        });

        await harness.Processor.HandleAsync(new AdminSecurityCodeIssued
        {
            EventId = Guid.NewGuid(),
            OccurredAt = DateTimeOffset.UtcNow,
            CorrelationId = "corr-sms",
            AccountId = "admin-1",
            Tenant = Tenants.Admin,
            Purpose = AdminSecurityPurposes.PhoneVerify,
            Channel = AdminSecurityChannels.Sms,
            Email = "admin@blogopedia.dev",
            PhoneNumber = "+61412345678",
            DisplayName = "Blogopedia Admin",
            Code = "778899",
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5)
        });

        Assert.Single(harness.EmailSender.Sent);
        Assert.Contains("654321", harness.EmailSender.Sent[0].HtmlBody, StringComparison.Ordinal);

        Assert.Single(harness.SmsSender.Sent);
        Assert.Equal("+61412345678", harness.SmsSender.Sent[0].To);
        Assert.Contains("778899", harness.SmsSender.Sent[0].Body, StringComparison.Ordinal);

        var rows = harness.History.All();
        Assert.Equal(2, rows.Count);
        Assert.Contains(rows, row => row.Channel == NotificationChannels.Email && row.Status == NotificationHistoryStatuses.Sent);
        Assert.Contains(rows, row => row.Channel == NotificationChannels.Sms && row.RecipientPhone == "+61412345678" && row.Status == NotificationHistoryStatuses.Sent);
    }

    [Fact]
    public async Task Handle_AdminSecurityCodeIssued_SmsFailureRetriesViaSmsSender()
    {
        var smsSender = new RecordingSmsSender { FailNext = true };
        var harness = CreateHarness(smsSender: smsSender, retryDelaySeconds: 0);

        await harness.Processor.HandleAsync(new AdminSecurityCodeIssued
        {
            EventId = Guid.NewGuid(),
            OccurredAt = DateTimeOffset.UtcNow,
            CorrelationId = "corr-sms-retry",
            AccountId = "admin-1",
            Tenant = Tenants.Admin,
            Purpose = AdminSecurityPurposes.TwoFactorToggle,
            Channel = AdminSecurityChannels.Sms,
            PhoneNumber = "+61412345678",
            DisplayName = "Blogopedia Admin",
            Code = "112233",
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5)
        });

        var failed = Assert.Single(harness.History.All());
        Assert.Equal(NotificationHistoryStatuses.Failed, failed.Status);
        Assert.Empty(smsSender.Sent);

        await harness.Processor.RetryDueAsync();

        var sent = Assert.Single(harness.History.All());
        Assert.Equal(NotificationHistoryStatuses.Sent, sent.Status);
        Assert.Single(smsSender.Sent);
    }

    [Fact]
    public async Task Handle_AdminSecurityCodeIssued_IdentityConfigChangeUsesConsoleCopy()
    {
        var harness = CreateHarness();

        await harness.Processor.HandleAsync(new AdminSecurityCodeIssued
        {
            EventId = Guid.NewGuid(),
            OccurredAt = DateTimeOffset.UtcNow,
            CorrelationId = "corr-identity-console",
            AccountId = "identity-admin-1",
            Tenant = Tenants.Admin,
            Purpose = AdminSecurityPurposes.IdentityConfigChange,
            Channel = AdminSecurityChannels.Email,
            Email = "identity-admin@blogopedia.dev",
            DisplayName = "Blogopedia Identity Admin",
            Code = "445566",
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5)
        });

        var email = Assert.Single(harness.EmailSender.Sent);
        Assert.Equal("identity-admin@blogopedia.dev", email.To);
        Assert.Contains("445566", email.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("Confirm identity configuration changes", email.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_AdminAccountSecurityChanged_SendsSecurityNoticeEmail()
    {
        var harness = CreateHarness();

        await harness.Processor.HandleAsync(new AdminAccountSecurityChanged
        {
            EventId = Guid.NewGuid(),
            OccurredAt = DateTimeOffset.UtcNow,
            CorrelationId = "corr-sec",
            AccountId = "admin-1",
            Tenant = Tenants.Admin,
            Change = AdminSecurityChanges.TwoFactorDisabled,
            Email = "admin@blogopedia.dev",
            DisplayName = "Blogopedia Admin"
        });

        var email = Assert.Single(harness.EmailSender.Sent);
        Assert.Equal("admin@blogopedia.dev", email.To);
        Assert.Contains("Two-factor verification was disabled", email.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MailtrapSmsSender_UsesDevelopmentFallbackOrHttpEndpointAndRequiresCredentialsInProduction()
    {
        var devFallback = new DevelopmentLoggingSmsSender(Log.Logger);
        var devSender = new MailtrapSmsSender(
            Options.Create(new SmsOptions()),
            Options.Create(new EmailOptions()),
            new StubHttpClientFactory(_ => new HttpResponseMessage(HttpStatusCode.OK)),
            new TestHostEnvironment { EnvironmentName = Environments.Development },
            devFallback,
            Log.Logger);

        await devSender.SendAsync(new SmsMessage { To = "+61412345678", Body = "Code 123456" });

        var prodSender = new MailtrapSmsSender(
            Options.Create(new SmsOptions()),
            Options.Create(new EmailOptions()),
            new StubHttpClientFactory(_ => new HttpResponseMessage(HttpStatusCode.OK)),
            new TestHostEnvironment { EnvironmentName = Environments.Production },
            devFallback,
            Log.Logger);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            prodSender.SendAsync(new SmsMessage { To = "+61412345678", Body = "Code 123456" }));

        HttpRequestMessage? captured = null;
        var httpSender = new MailtrapSmsSender(
            Options.Create(new SmsOptions
            {
                From = "Blogopedia",
                Mailtrap = new MailtrapSmsOptions
                {
                    ApiEndpoint = "https://sms.example.test/send",
                    ApiToken = "test-token"
                }
            }),
            Options.Create(new EmailOptions()),
            new StubHttpClientFactory(req =>
            {
                captured = req;
                return new HttpResponseMessage(HttpStatusCode.OK);
            }),
            new TestHostEnvironment { EnvironmentName = Environments.Production },
            devFallback,
            Log.Logger);

        await httpSender.SendAsync(new SmsMessage { To = "+61412345678", Body = "Code 999888" });
        Assert.NotNull(captured);
        Assert.Equal("Bearer", captured.Headers.Authorization?.Scheme);
        Assert.Equal("test-token", captured.Headers.Authorization?.Parameter);
    }

    private static Harness CreateHarness(
        RecordingEmailSender? emailSender = null,
        RecordingSmsSender? smsSender = null,
        int maxAttempts = 8,
        int retryDelaySeconds = 30)
    {
        emailSender ??= new RecordingEmailSender();
        smsSender ??= new RecordingSmsSender();
        var history = new InMemoryNotificationHistoryStore();
        var templates = new InMemoryEmailTemplateStore(
            Options.Create(new AzureStorageOptions()),
            new TestHostEnvironment());
        templates.Set(EmailTemplateNames.AdminTwoFactor, "Hello [displayName], code [code], expires [expiresInMinutes]");
        templates.Set(EmailTemplateNames.AdminPasswordReset, "Hello [displayName], reset [resetUrl]");
        templates.Set(EmailTemplateNames.AdminSecurityCode, "[purposeHeading]: Hello [displayName], code [code], expires [expiresInMinutes]");
        templates.Set(EmailTemplateNames.AdminSecurityChanged, "[changeHeading]: [changeSummary]");
        templates.Set(EmailTemplateNames.AdminSecurityCodeSms, "Blogopedia [purposeLabel]: [code] ([expiresInMinutes]m)");
        templates.Set(EmailTemplateNames.UserEmailConfirmation, "Hello [displayName], confirm [confirmationUrl]");
        templates.Set(EmailTemplateNames.UserPasswordReset, "Hello [displayName], reset [resetUrl]");
        templates.Set(EmailTemplateNames.UserTwoFactor, "Hello [displayName], code [code], expires [expiresInMinutes]");
        templates.Set(EmailTemplateNames.UserSecurityCode, "[purposeHeading]: Hello [displayName], code [code], expires [expiresInMinutes]");
        templates.Set(EmailTemplateNames.UserSecurityChanged, "[changeHeading]: [changeSummary]");
        templates.Set(EmailTemplateNames.UserSecurityCodeSms, "Blogopedia [purposeLabel]: [code] ([expiresInMinutes]m)");

        var processor = new NotificationEmailProcessor(
            history,
            templates,
            new EmailTemplateRenderer(Log.Logger),
            emailSender,
            smsSender,
            Options.Create(new NotificationRetryOptions
            {
                MaxAttempts = maxAttempts,
                RetryDelaySeconds = retryDelaySeconds
            }),
            Log.Logger);

        return new Harness(processor, history, emailSender, smsSender);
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
        RecordingEmailSender EmailSender,
        RecordingSmsSender SmsSender);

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

    private sealed class RecordingSmsSender : ISmsSender
    {
        public List<SmsMessage> Sent { get; } = [];

        public bool FailNext { get; set; }

        public bool AlwaysFail { get; set; }

        public Task SendAsync(SmsMessage message, CancellationToken cancellationToken = default)
        {
            if (AlwaysFail || FailNext)
            {
                FailNext = false;
                throw new InvalidOperationException("SMS gateway unavailable");
            }

            Sent.Add(message);
            return Task.CompletedTask;
        }
    }

    private sealed class StubHttpClientFactory(Func<HttpRequestMessage, HttpResponseMessage> responder) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new StubHttpMessageHandler(responder));
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(responder(request));
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "NotificationService.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
