using Lms.SharedKernel.Common;

namespace Lms.SharedKernel.Tests;

public sealed class ResultTests
{
    [Fact]
    public void Successful_result_has_no_error()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
    }

    [Fact]
    public void Failure_result_exposes_the_error()
    {
        var result = Result.Failure(new Error("not_found", "Course not found", ErrorType.NotFound));

        Assert.False(result.IsSuccess);
        Assert.Equal("not_found", result.Error!.Code);
        Assert.Equal("Course not found", result.Error.Description);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public void Typed_result_exposes_value_on_success()
    {
        var result = Result<int>.Success(42);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void Typed_result_throws_when_value_is_read_after_failure()
    {
        var result = Result<int>.Failure("conflict", "Conflict");

        Assert.False(result.IsSuccess);
        Assert.Throws<InvalidOperationException>(() => _ = result.Value);
    }
}

public sealed class GuardTests
{
    [Fact]
    public void ThrowIfNull_throws_for_null()
    {
        Assert.Throws<ArgumentNullException>(() => Guard.ThrowIfNull<string>(null, "value"));
    }

    [Fact]
    public void ThrowIfNullOrWhiteSpace_returns_the_value()
    {
        var value = Guard.ThrowIfNullOrWhiteSpace(" hello ", "value");

        Assert.Equal(" hello ", value);
    }

    [Fact]
    public void ThrowIfNullOrWhiteSpace_throws_for_whitespace()
    {
        Assert.Throws<ArgumentException>(() => Guard.ThrowIfNullOrWhiteSpace("   ", "value"));
    }
}