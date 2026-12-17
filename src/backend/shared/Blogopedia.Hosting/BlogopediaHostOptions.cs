namespace Blogopedia.Hosting;

public sealed class BlogopediaHostOptions
{
    public bool EnableOpenApi { get; set; } = true;

    public bool MapControllers { get; set; } = true;
}
