namespace NotificationService.Application.Options;

public sealed class AzureStorageOptions
{
    public const string SectionName = "AzureStorage";

    public bool UseInMemory { get; set; }

    public string ConnectionString { get; set; } = "UseDevelopmentStorage=true";

    public string HistoryTableName { get; set; } = "NotificationHistory";

    public string TemplateContainerName { get; set; } = "notification-templates";

    public string TemplateDirectory { get; set; } = "Templates";
}
