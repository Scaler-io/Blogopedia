namespace Blogopedia.Hosting;

public sealed class BlogopediaRedisOptions
{
    public const string SectionName = "Blogopedia:Redis";

    public string? Configuration { get; set; }

    public string InstanceName { get; set; } = "blogopedia:";
}
