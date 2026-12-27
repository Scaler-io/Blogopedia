using System.Text.RegularExpressions;
using Microsoft.Extensions.Hosting;
using MimeKit;

namespace NotificationService.Infrastructure.Email;

public static class EmailLinkedImages
{
    private static readonly Regex ContentIdPattern = new(
        @"cid:([A-Za-z0-9._-]+)",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static string ResolveIllustrationDirectory(IHostEnvironment environment, string templateDirectory)
    {
        var candidates = new[]
        {
            Path.Combine(environment.ContentRootPath, templateDirectory, "illustrations"),
            Path.Combine(AppContext.BaseDirectory, templateDirectory, "illustrations")
        };

        return candidates.FirstOrDefault(Directory.Exists) ?? candidates[0];
    }

    public static void AddLinkedImages(BodyBuilder builder, string html, string illustrationDirectory)
    {
        builder.HtmlBody = html;
        var contentIds = ContentIdPattern.Matches(html)
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var contentId in contentIds)
        {
            var path = Path.Combine(illustrationDirectory, contentId);
            if (!File.Exists(path))
            {
                throw new FileNotFoundException($"Email illustration {contentId} was not found.", path);
            }

            var resource = builder.LinkedResources.Add(path);
            resource.ContentId = contentId;
        }
    }
}
