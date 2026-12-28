using MediaProcessorWorker.Constants.Media;

namespace MediaProcessorWorker.Models.Media;

public sealed record ProcessingUpdate(string Status, string? FailureReason = null, int? Width = null, int? Height = null)
{
    public static ProcessingUpdate Started() => new(MediaProcessingStatus.Processing);

    public static ProcessingUpdate Completed(int width, int height) =>
        new(MediaProcessingStatus.Ready, Width: width, Height: height);

    public static ProcessingUpdate Failed(string reason) => new(MediaProcessingStatus.Failed, reason);
}
