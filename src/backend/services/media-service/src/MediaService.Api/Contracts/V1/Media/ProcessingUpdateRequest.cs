namespace MediaService.Api.Contracts.V1.Media;

public sealed class ProcessingUpdateRequest
{
    public string Status { get; set; } = string.Empty;

    public string? FailureReason { get; set; }

    public int? Width { get; set; }

    public int? Height { get; set; }
}
