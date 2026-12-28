namespace MediaService.Infrastructure.Options;

public sealed class MediaDatabaseOptions
{
    public const string SectionName = "MediaDatabase";

    public string Name { get; set; } = "media_db";

    public bool MigrateOnStartup { get; set; } = true;
}
