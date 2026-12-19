namespace Blogopedia.Contracts.Http;

public sealed class Result<T> : Result
{
    private readonly T _value;

    private Result(T value, ApiError? error)
        : base(error)
    {
        _value = value;
    }

    public T Value => IsSuccess
        ? _value
        : throw new InvalidOperationException("A failed result has no value.");

    public static Result<T> Success(T value) => new(value, null);

    public static new Result<T> Failure(ApiError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result<T>(default!, error);
    }

    public Result<TOut> Map<TOut>(Func<T, TOut> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return IsSuccess ? Result<TOut>.Success(map(_value)) : Result<TOut>.Failure(Error);
    }
}
