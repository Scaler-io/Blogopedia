using MediaProcessorWorker.Abstractions.Media;
using MediaProcessorWorker.Constants.Media;
using MediaProcessorWorker.Models.Media;
using MediaProcessorWorker.Options;
using Microsoft.Extensions.Options;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Processing;

namespace MediaProcessorWorker.Imaging.Media;

public sealed class ImageDerivativeBuilder(IOptions<MediaProcessorOptions> options) : IImageDerivativeBuilder
{
    private readonly MediaProcessorOptions _options = options.Value;

    public ImageDerivatives Build(byte[] original, string kind)
    {
        using var image = Image.Load(original);
        var width = image.Width;
        var height = image.Height;
        var thumbnail = Encode(Resize(image, _options.ThumbnailMaxPixels));
        var cover = string.Equals(kind, MediaKinds.Cover, StringComparison.Ordinal)
            ? Encode(Resize(image, _options.CoverMaxPixels))
            : null;
        var avatar = string.Equals(kind, MediaKinds.Avatar, StringComparison.Ordinal)
            ? Encode(Square(image, _options.AvatarPixels))
            : null;

        return new ImageDerivatives
        {
            Thumbnail = thumbnail,
            Cover = cover,
            Avatar = avatar,
            Width = width,
            Height = height,
            ContentType = MediaContentTypes.Jpeg
        };
    }

    private static Image Resize(Image source, int maxSize) =>
        source.Clone(context => context.Resize(new ResizeOptions
        {
            Mode = ResizeMode.Max,
            Size = new Size(maxSize, maxSize)
        }));

    private static Image Square(Image source, int size) =>
        source.Clone(context => context.Resize(new ResizeOptions
        {
            Mode = ResizeMode.Crop,
            Size = new Size(size, size)
        }));

    private byte[] Encode(Image image)
    {
        using (image)
        using (var stream = new MemoryStream())
        {
            image.Save(stream, new JpegEncoder { Quality = _options.JpegQuality });
            return stream.ToArray();
        }
    }
}
