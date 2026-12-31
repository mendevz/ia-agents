namespace Store.Api.Results;

internal enum ErrorType
{
    Conflict,
}

internal sealed record Error(string Code, string Message, ErrorType Type)
{
    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);
}
