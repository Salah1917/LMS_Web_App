namespace Lms.SharedKernel.Common;

/// <summary>
/// Result for operations without a payload.
/// </summary>
public class Result
{
    protected Result(bool success, Error? error)
    {
        IsSuccess = success;
        Error = success ? null : error ?? new Error("failure", "An unexpected failure occurred.");
    }

    public bool IsSuccess { get; }

    public Error? Error { get; }

    public static Result Success() => new(true, null);

    public static Result Failure(Error error) => new(false, error);

    public static Result Failure(string code, string description) => Failure(new Error(code, description));
}

/// <summary>
/// Result for operations that return a payload.
/// </summary>
public class Result<T> : Result
{
    private readonly T? _value;

    private Result(bool success, T? value, Error? error)
        : base(success, error)
    {
        _value = value;
    }

    public static Result<T> Success(T value) => new(true, value, null);

    public new static Result<T> Failure(Error error) => new(false, default, error);

    public new static Result<T> Failure(string code, string description)
        => new(false, default, new Error(code, description));

    public T Value => IsSuccess ? _value! : throw new InvalidOperationException("Cannot read the value of a failed result.");
}