using MediaProcessorWorker.Constants.Media;
using MediaProcessorWorker.Imaging.Media;
using MediaProcessorWorker.Options;
using SkiaSharp;

namespace MediaProcessorWorker.Tests.Unit.Media;

[Trait("Category", "Unit")]
public sealed class ImageDerivativeBuilderTests
{
    private static readonly MediaProcessorOptions Options = new()
    {
        ThumbnailMaxPixels = 40,
        CoverMaxPixels = 100,
        AvatarPixels = 32
    };

    [Theory]
    [InlineData(SKEncodedImageFormat.Jpeg)]
    [InlineData(SKEncodedImageFormat.Png)]
    [InlineData(SKEncodedImageFormat.Webp)]
    public void CoverKeepsAspectRatio(SKEncodedImageFormat format)
    {
        var derivatives = Create().Build(Image(200, 100, format), MediaKinds.Cover);

        Assert.Equal(200, derivatives.Width);
        Assert.Equal(100, derivatives.Height);
        Assert.Equal(MediaContentTypes.Jpeg, derivatives.ContentType);
        AssertSize(derivatives.Thumbnail, 40, 20);
        AssertSize(derivatives.Cover!, 100, 50);
        Assert.Null(derivatives.Avatar);
    }

    [Fact]
    public void AvatarIsSquare()
    {
        var derivatives = Create().Build(Image(100, 200, SKEncodedImageFormat.Png), MediaKinds.Avatar);

        AssertSize(derivatives.Thumbnail, 20, 40);
        AssertSize(derivatives.Avatar!, 32, 32);
        Assert.Null(derivatives.Cover);
    }

    [Fact]
    public void UndecodableImageThrows()
    {
        Assert.Throws<InvalidDataException>(() => Create().Build("not-an-image"u8.ToArray(), MediaKinds.Cover));
    }

    private static ImageDerivativeBuilder Create() =>
        new(Microsoft.Extensions.Options.Options.Create(Options));

    private static byte[] Image(int width, int height, SKEncodedImageFormat format)
    {
        using var image = new SKBitmap(width, height);
        image.Erase(SKColors.SeaGreen);
        using var encoded = image.Encode(format, 90);
        return encoded.ToArray();
    }

    private static void AssertSize(byte[] bytes, int width, int height)
    {
        using var data = SKData.CreateCopy(bytes);
        using var codec = SKCodec.Create(data);
        Assert.Equal(SKEncodedImageFormat.Jpeg, codec.EncodedFormat);
        Assert.Equal(width, codec.Info.Width);
        Assert.Equal(height, codec.Info.Height);
    }
}
