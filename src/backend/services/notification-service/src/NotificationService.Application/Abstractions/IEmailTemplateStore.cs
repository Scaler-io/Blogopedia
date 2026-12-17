namespace NotificationService.Application.Abstractions;

public interface IEmailTemplateStore
{
    Task EnsureSeededAsync(CancellationToken cancellationToken = default);

    Task<string> GetTemplateAsync(string templateName, CancellationToken cancellationToken = default);
}
