namespace MediaService.Application.Models.Media;

public sealed class ProcessingUpdateInput
{
    public string Status { get; set; } = string.Empty;

    public string? FailureReason { get; set; }

    public int? Width { get; set; }

    public int? Height { get; set; }
}
