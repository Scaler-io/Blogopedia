using MediaProcessorWorker.Abstractions.Media;
using MediaProcessorWorker.Constants.Media;
using MediaProcessorWorker.Models.Media;
using MediaProcessorWorker.Options;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace MediaProcessorWorker.Imaging.Media;

public sealed class ImageDerivativeBuilder(IOptions<MediaProcessorOptions> options) : IImageDerivativeBuilder
{
    private const string DecodeFailed = "The image could not be decoded.";
    private const string EncodeFailed = "The image derivative could not be encoded.";
    private const int MinimumPixels = 1;
    private static readonly SKSamplingOptions Sampling = new(SKFilterMode.Linear, SKMipmapMode.Linear);

    private readonly MediaProcessorOptions _options = options.Value;

    public ImageDerivatives Build(byte[] original, string kind)
    {
        using var bitmap = Decode(original);
        using var image = SKImage.FromBitmap(bitmap);
        var width = image.Width;
        var height = image.Height;
        var thumbnail = Resize(image, _options.ThumbnailMaxPixels);
        var cover = string.Equals(kind, MediaKinds.Cover, StringComparison.Ordinal)
            ? Resize(image, _options.CoverMaxPixels)
            : null;
        var avatar = string.Equals(kind, MediaKinds.Avatar, StringComparison.Ordinal)
            ? Square(image, _options.AvatarPixels)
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

    private static SKBitmap Decode(byte[] original)
    {
        using var data = SKData.CreateCopy(original);
        using var codec = SKCodec.Create(data) ?? throw new InvalidDataException(DecodeFailed);
        if (codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
        {
            throw new InvalidDataException(DecodeFailed);
        }

        var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        var bitmap = new SKBitmap(info);
        if (codec.GetPixels(info, bitmap.GetPixels()) != SKCodecResult.Success)
        {
            bitmap.Dispose();
            throw new InvalidDataException(DecodeFailed);
        }

        return bitmap;
    }

    private byte[] Resize(SKImage source, int maxSize)
    {
        var scale = Math.Min((double)maxSize / source.Width, (double)maxSize / source.Height);
        var width = Math.Max(MinimumPixels, (int)Math.Round(source.Width * scale));
        var height = Math.Max(MinimumPixels, (int)Math.Round(source.Height * scale));
        return Render(source, SKRect.Create(source.Width, source.Height), width, height);
    }

    private byte[] Square(SKImage source, int size)
    {
        var side = Math.Min(source.Width, source.Height);
        var left = (source.Width - side) / 2f;
        var top = (source.Height - side) / 2f;
        return Render(source, SKRect.Create(left, top, side, side), size, size);
    }

    private byte[] Render(SKImage source, SKRect region, int width, int height)
    {
        var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Opaque);
        using var surface = SKSurface.Create(info) ?? throw new InvalidOperationException(EncodeFailed);
        surface.Canvas.Clear(SKColors.White);
        surface.Canvas.DrawImage(source, region, SKRect.Create(width, height), Sampling);
        using var rendered = surface.Snapshot();
        using var encoded = rendered.Encode(SKEncodedImageFormat.Jpeg, _options.JpegQuality)
            ?? throw new InvalidOperationException(EncodeFailed);
        return encoded.ToArray();
    }
}
