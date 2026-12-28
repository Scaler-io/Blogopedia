using MediaService.Domain.Rules.Media;
using MediaService.Tests.Fixtures.Data;

namespace MediaService.Tests.Unit.Media;

[Trait("Category", "Unit")]
public sealed class ContentSnifferTests
{
    [Fact]
    public void DetectsJpegPngWebpAndPdf()
    {
        Assert.Equal("image/jpeg", ContentSniffer.Detect(SampleBytes.Jpeg));
        Assert.Equal("image/png", ContentSniffer.Detect(SampleBytes.Png));
        Assert.Equal("application/pdf", ContentSniffer.Detect(SampleBytes.Pdf));
        Assert.Equal(
            "image/webp",
            ContentSniffer.Detect("RIFF....WEBP"u8.ToArray()));
    }

    [Fact]
    public void RejectsRenamedNonImageBytes()
    {
        Assert.Null(ContentSniffer.Detect(SampleBytes.Text));
    }
}
