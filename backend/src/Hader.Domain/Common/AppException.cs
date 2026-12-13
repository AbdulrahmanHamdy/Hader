namespace Hader.Domain.Common;

/// <summary>
/// Represents a controlled domain or application failure mapped to RFC 7807 ProblemDetails.
/// </summary>
public sealed class AppException : Exception
{
    public int StatusCode { get; }
    public string ErrorCode { get; }
    public IReadOnlyDictionary<string, string[]>? ValidationErrors { get; }

    public AppException(
        int statusCode,
        string errorCode,
        string message,
        IReadOnlyDictionary<string, string[]>? validationErrors = null)
        : base(message)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
        ValidationErrors = validationErrors;
    }

    public static AppException BadRequest(string errorCode, string message) =>
        new(400, errorCode, message);

    public static AppException Unauthorized(string errorCode, string message) =>
        new(401, errorCode, message);

    public static AppException Forbidden(string errorCode, string message) =>
        new(403, errorCode, message);

    public static AppException NotFound(string message, string errorCode = ErrorCodes.NotFound) =>
        new(404, errorCode, message);

    public static AppException Conflict(string errorCode, string message) =>
        new(409, errorCode, message);

    public static AppException Unprocessable(string errorCode, string message) =>
        new(422, errorCode, message);
}
