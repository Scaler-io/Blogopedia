using Blogopedia.Contracts.Http;

namespace Blogopedia.Shared.Tests.Unit.Results;

[Trait("Category", "Unit")]
public sealed class ResultTests
{
    [Fact]
    public void Success_exposes_value_and_no_error()
    {
        var result = Result<string>.Success("post-1");

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.Equal("post-1", result.Value);
    }

    [Fact]
    public void Failure_exposes_error_and_blocks_value()
    {
        var result = Result<string>.Failure(ApiError.NotFound("Post was not found."));

        Assert.False(result.IsSuccess);
        Assert.Equal(ApiErrorType.NotFound, result.Error!.Type);
        Assert.Equal(ErrorCodes.NotFound, result.Error.Code);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Map_transforms_success_and_keeps_failure()
    {
        var conflict = ApiError.Conflict("Post is already published.", "post_already_published");

        var mapped = Result<int>.Success(2).Map(value => value * 10);
        var failed = Result<int>.Failure(conflict).Map(value => value * 10);

        Assert.Equal(20, mapped.Value);
        Assert.Same(conflict, failed.Error);
    }

    [Fact]
    public void Validation_error_uses_validation_code_and_details()
    {
        var error = ApiError.Validation([new ErrorDetail { Field = "title", Issue = "Title is required." }]);

        Assert.Equal(ApiErrorType.Validation, error.Type);
        Assert.Equal(ErrorCodes.ValidationFailed, error.Code);
        Assert.Single(error.Details);
    }

    [Fact]
    public void ApiException_carries_error()
    {
        var error = ApiError.Forbidden();

        var exception = new ApiException(error);

        Assert.Same(error, exception.Error);
        Assert.Equal(error.Message, exception.Message);
    }
}
