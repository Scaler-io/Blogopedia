using System.Text;
using System.Text.Json;
using Blogopedia.Observability;
using NotificationService.Domain.Entities;

namespace NotificationService.Application.Services;

public sealed class EmailTemplateRenderer(Serilog.ILogger logger)
{
    public string Render(string template, string placeholderData)
    {
        logger.Here().MethodEntered();
        try
        {
            var placeholders = JsonSerializer.Deserialize<List<EmailPlaceholder>>(placeholderData) ?? [];
            var builder = new StringBuilder(template);
            foreach (var placeholder in placeholders)
            {
                builder.Replace(placeholder.Key, placeholder.Value);
            }

            return builder.ToString();
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}
