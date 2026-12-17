using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NotificationService.Application.Abstractions;
using NotificationService.Application.Options;
using NotificationService.Domain.Enums;

namespace NotificationService.Infrastructure.Persistence;

public sealed class InMemoryEmailTemplateStore(
    IOptions<AzureStorageOptions> options,
    IHostEnvironment environment) : IEmailTemplateStore
{
    private readonly Dictionary<string, string> _templates = new(StringComparer.OrdinalIgnoreCase);

    public Task EnsureSeededAsync(CancellationToken cancellationToken = default)
    {
        foreach (var templateName in new[] { EmailTemplateNames.AdminTwoFactor, EmailTemplateNames.AdminPasswordReset })
        {
            if (_templates.ContainsKey(templateName))
            {
                continue;
            }

            var path = ResolveTemplatePath(templateName);
            _templates[templateName] = File.ReadAllText(path);
        }

        return Task.CompletedTask;
    }

    public Task<string> GetTemplateAsync(string templateName, CancellationToken cancellationToken = default)
    {
        if (_templates.TryGetValue(templateName, out var template))
        {
            return Task.FromResult(template);
        }

        var path = ResolveTemplatePath(templateName);
        template = File.ReadAllText(path);
        _templates[templateName] = template;
        return Task.FromResult(template);
    }

    public void Set(string templateName, string html) => _templates[templateName] = html;

    private string ResolveTemplatePath(string templateName)
    {
        var fileName = $"{templateName}.html";
        var candidates = new[]
        {
            Path.Combine(environment.ContentRootPath, options.Value.TemplateDirectory, fileName),
            Path.Combine(AppContext.BaseDirectory, options.Value.TemplateDirectory, fileName)
        };

        return candidates.FirstOrDefault(File.Exists)
            ?? throw new FileNotFoundException($"Email template {fileName} was not found.");
    }
}
