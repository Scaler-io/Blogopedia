namespace Blogopedia.Contracts.Http;

public sealed class ErrorResponse
{
    public string TraceId { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public IReadOnlyList<ErrorDetail> Details { get; set; } = [];
}
