namespace EventManagement.Application.Common.Exceptions;

public abstract class AppException : Exception
{
    public int StatusCode { get; }
    public string ErrorCode { get; }
    public IDictionary<string, string[]>? Errors { get; }

    protected AppException(
        string message,
        int statusCode,
        string errorCode,
        IDictionary<string, string[]>? errors = null)
        : base(message)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
        Errors = errors;
    }
}

public sealed class BadRequestException(string message, string errorCode = "bad_request")
    : AppException(message, 400, errorCode);

public sealed class UnauthorizedException(string message, string errorCode = "unauthorized")
    : AppException(message, 401, errorCode);

public sealed class ForbiddenException(string message, string errorCode = "forbidden")
    : AppException(message, 403, errorCode);

public sealed class NotFoundException(string message, string errorCode = "not_found")
    : AppException(message, 404, errorCode);

public sealed class ConflictException(string message, string errorCode = "conflict")
    : AppException(message, 409, errorCode);

public sealed class ValidationAppException(IDictionary<string, string[]> errors)
    : AppException("One or more validation errors occurred.", 400, "validation_error", errors);
