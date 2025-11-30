namespace PaymentGateway.Api.Enums;

public class ErrorActivity
{
    public string Message { get; set; } = string.Empty;
    public string ErrorCode { get; set; } = string.Empty;
    public List<string>? Errors { get; set; }

    // Validation Error
    public static ErrorActivity ValidationError(List<string> errors)
    {
        return new ErrorActivity
        {
            Message = "Validation failed",
            ErrorCode = "VALIDATION_ERROR",
            Errors = errors
        };
    }

    // Not Found Error
    public static ErrorActivity NotFoundError(Guid paymentId)
    {
        return new ErrorActivity
        {
            Message = $"Payment with id '{paymentId}' was not found",
            ErrorCode = "PAYMENT_NOT_FOUND"
        };
    }

    // Bad Request Error
    public static ErrorActivity BadRequestError(string message = "Bad request")
    {
        return new ErrorActivity
        {
            Message = message,
            ErrorCode = "BAD_REQUEST"
        };
    }

    // Service Unavailable Error
    public static ErrorActivity ServiceUnavailableError(string? additionalMessage = null)
    {
        var message = "Bank service is currently unavailable";
        if (!string.IsNullOrWhiteSpace(additionalMessage))
        {
            message = $"{message}. {additionalMessage}";
        }

        return new ErrorActivity
        {
            Message = message,
            ErrorCode = "SERVICE_UNAVAILABLE"
        };
    }
}

