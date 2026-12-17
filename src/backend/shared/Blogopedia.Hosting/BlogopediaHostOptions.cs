using Microsoft.AspNetCore.Builder;

namespace Blogopedia.Hosting;

public sealed class BlogopediaHostOptions
{
    public bool EnableOpenApi { get; set; } = true;

    public bool MapControllers { get; set; } = true;

    public bool MapRazorPages { get; set; }

    public Action<WebApplication>? ConfigureBeforeAuthorization { get; set; }
}
