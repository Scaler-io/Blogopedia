using MimeKit;
using NotificationService.Infrastructure.Email;

namespace NotificationService.Tests.Unit.Email;

[Trait("Category", "Unit")]
public sealed class EmailLinkedImagesTests
{
    [Fact]
    public void AddLinkedImages_AttachesEachReferencedIllustration()
    {
        var directory = Path.Combine(Path.GetTempPath(), "blogopedia-email-images-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var imagePath = Path.Combine(directory, "brand-mark.png");
        File.WriteAllBytes(imagePath, [137, 80, 78, 71]);

        try
        {
            var builder = new BodyBuilder();
            EmailLinkedImages.AddLinkedImages(
                builder,
                """<img src="cid:brand-mark.png" alt="Blogopedia" />""",
                directory);

            var resource = Assert.Single(builder.LinkedResources);
            Assert.Equal("brand-mark.png", resource.ContentId);
            Assert.Contains("cid:brand-mark.png", builder.HtmlBody, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void AddLinkedImages_ThrowsWhenAnIllustrationIsMissing()
    {
        var directory = Path.Combine(Path.GetTempPath(), "blogopedia-email-images-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        try
        {
            var builder = new BodyBuilder();
            Assert.Throws<FileNotFoundException>(() =>
                EmailLinkedImages.AddLinkedImages(
                    builder,
                    """<img src="cid:missing.png" alt="" />""",
                    directory));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
