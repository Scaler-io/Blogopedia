namespace MediaService.Application.Options;

public sealed class MediaStorageOptions
{
    public const string SectionName = "MediaStorage";

    public bool UseInMemory { get; set; }

    public string ConnectionString { get; set; } = string.Empty;

    public string ContainerName { get; set; } = "media";

    /// <summary>
    /// Browser-facing blob endpoint used in SAS URLs. Empty keeps the storage account endpoint.
    /// </summary>
    public string PublicBlobEndpoint { get; set; } = string.Empty;

    public int UploadSasMinutes { get; set; } = 10;

    public int ReadSasMinutes { get; set; } = 5;

    public int SweepIntervalSeconds { get; set; } = 30;

    public string[] CorsOrigins { get; set; } = [];
}
