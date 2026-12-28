namespace MediaService.Tests.Fixtures.Data;

public static class SampleBytes
{
    public static readonly byte[] Jpeg =
    [
        0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01, 0x01, 0x00, 0x00, 0x01
    ];

    public static readonly byte[] Png =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52
    ];

    public static readonly byte[] Pdf = "%PDF-1.4 test"u8.ToArray();

    public static readonly byte[] Text = "not-an-image"u8.ToArray();

    public static byte[] OversizedAvatar()
    {
        var bytes = new byte[(2 * 1024 * 1024) + 1];
        Jpeg.CopyTo(bytes, 0);
        return bytes;
    }
}
