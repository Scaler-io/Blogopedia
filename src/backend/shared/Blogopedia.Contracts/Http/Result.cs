using System.Diagnostics.CodeAnalysis;

namespace Blogopedia.Contracts.Http;

public class Result
{
    protected Result(ApiError? error)
    {
        Error = error;
    }

    public ApiError? Error { get; }

    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    public static Result Success() => new(null);

    public static Result Failure(ApiError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result(error);
    }
}
