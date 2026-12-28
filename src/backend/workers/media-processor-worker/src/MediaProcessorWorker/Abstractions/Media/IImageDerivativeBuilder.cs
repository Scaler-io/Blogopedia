using MediaProcessorWorker.Models.Media;

namespace MediaProcessorWorker.Abstractions.Media;

public interface IImageDerivativeBuilder
{
    ImageDerivatives Build(byte[] original, string kind);
}
