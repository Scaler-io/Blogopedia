using Blogopedia.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NotificationService.Application.Abstractions;
using NotificationService.Application.Options;
using NotificationService.Application.Services;
using NotificationService.Infrastructure.Email;
using NotificationService.Infrastructure.Hosting;
using NotificationService.Infrastructure.Messaging;
using NotificationService.Infrastructure.Persistence;
using NotificationService.Infrastructure.Sms;

namespace NotificationService.Infrastructure;

public static class NotificationServiceCollectionExtensions
{
    public static IServiceCollection AddNotificationServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AzureStorageOptions>(configuration.GetSection(AzureStorageOptions.SectionName));
        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));
        services.Configure<SmsOptions>(configuration.GetSection(SmsOptions.SectionName));
        services.Configure<NotificationRetryOptions>(configuration.GetSection(NotificationRetryOptions.SectionName));

        var storage = configuration.GetSection(AzureStorageOptions.SectionName).Get<AzureStorageOptions>()
            ?? new AzureStorageOptions();
        if (storage.UseInMemory)
        {
            services.AddSingleton<INotificationHistoryStore, InMemoryNotificationHistoryStore>();
            services.AddSingleton<IEmailTemplateStore, InMemoryEmailTemplateStore>();
        }
        else
        {
            services.AddSingleton<INotificationHistoryStore, AzureTableNotificationHistoryStore>();
            services.AddSingleton<IEmailTemplateStore, AzureBlobEmailTemplateStore>();
        }

        services.AddHttpClient("MailtrapSms");
        services.AddSingleton<EmailTemplateRenderer>();
        services.AddSingleton<IEmailSender, MailtrapSmtpEmailSender>();
        services.AddSingleton<DevelopmentLoggingSmsSender>();
        services.AddSingleton<ISmsSender, MailtrapSmsSender>();
        services.AddScoped<NotificationEmailProcessor>();
        services.AddHostedService<NotificationStorageBootstrapper>();
        services.AddHostedService<NotificationRetryHostedService>();
        services.AddBlogopediaRabbitMq(configuration, bus =>
        {
            bus.AddConsumer<AdminTwoFactorCodeIssuedConsumer>();
            bus.AddConsumer<AdminPasswordResetRequestedConsumer>();
            bus.AddConsumer<AdminSecurityCodeIssuedConsumer>();
            bus.AddConsumer<AdminAccountSecurityChangedConsumer>();
            bus.AddConsumer<UserEmailConfirmationRequestedConsumer>();
            bus.AddConsumer<UserPasswordResetRequestedConsumer>();
            bus.AddConsumer<UserTwoFactorCodeIssuedConsumer>();
            bus.AddConsumer<UserSecurityCodeIssuedConsumer>();
            bus.AddConsumer<UserAccountSecurityChangedConsumer>();
        });

        return services;
    }
}
