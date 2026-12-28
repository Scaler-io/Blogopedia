using MediaService.Domain.Constants.Media;

namespace MediaService.Application.Models.Media;

public sealed class DerivativeUpload
{
    public Stream? Thumbnail { get; set; }

    public Stream? Cover { get; set; }

    public Stream? Avatar { get; set; }

    public string ContentType { get; set; } = MediaContentTypes.Jpeg;
}
