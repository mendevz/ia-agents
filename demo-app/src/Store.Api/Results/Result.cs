namespace Store.Api.Results;

internal sealed class Result<T>
{
    private readonly T? _value;
    private readonly Error? _error;

    private Result(T? value, Error? error)
    {
        _value = value;
        _error = error;
    }

    public bool IsSuccess => _error is null;

    internal static Result<T> Create(T? value, Error? error) => new(value, error);

    public IResult ToHttpResult(Func<T, IResult> onSuccess) => _error switch
    {
        null => onSuccess(_value ?? throw new InvalidOperationException("A successful result always has a value.")),
        { Type: ErrorType.Conflict } => TypedResults.Problem(
            title: "Conflict",
            detail: _error.Message,
            statusCode: StatusCodes.Status409Conflict,
            extensions: new Dictionary<string, object?> { ["code"] = _error.Code }),
        { Type: ErrorType.Validation } => TypedResults.ValidationProblem(
            new Dictionary<string, string[]> { [_error.Field ?? ""] = [_error.Message] }),
        _ => throw new InvalidOperationException($"Unsupported error type {_error.Type}."),
    };
}

internal static class Result
{
    public static Result<T> Success<T>(T value) => Result<T>.Create(value, null);

    public static Result<T> Failure<T>(Error error) => Result<T>.Create(default, error);
}
