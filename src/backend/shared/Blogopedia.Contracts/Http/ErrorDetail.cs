namespace Blogopedia.Contracts.Http;

public sealed class ErrorDetail
{
    public string Field { get; set; } = string.Empty;

    public string Issue { get; set; } = string.Empty;
}
