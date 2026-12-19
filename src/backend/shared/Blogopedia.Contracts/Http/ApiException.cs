namespace Blogopedia.Contracts.Http;

public sealed class ApiException : Exception
{
    public ApiException(ApiError error)
        : base(error?.Message)
    {
        ArgumentNullException.ThrowIfNull(error);
        Error = error;
    }

    public ApiError Error { get; }
}
