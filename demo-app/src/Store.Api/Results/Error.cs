namespace Store.Api.Results;

internal enum ErrorType
{
    Conflict,
    Validation,
}

internal sealed record Error(string Code, string Message, ErrorType Type, string? Field = null)
{
    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);

    public static Error Validation(string field, string code, string message) => new(code, message, ErrorType.Validation, field);
}
