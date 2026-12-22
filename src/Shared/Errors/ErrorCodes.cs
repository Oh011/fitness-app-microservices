namespace Shared.Errors;

public static class ErrorCodes
{
    public const string AuthTokenInvalid = "AUTH_TOKEN_INVALID";
    public const string AuthAccountLocked = "AUTH_ACCOUNT_LOCKED";
    public const string AuthOtpCooldown = "AUTH_OTP_COOLDOWN";
    public const string ServiceUnavailable = "SRV_SERVICE_UNAVAILABLE";
    public const string RateLimitExceeded = "RATE_LIMIT_EXCEEDED";
    public const string Forbidden = "FORBIDDEN";
    public const string NotFound = "NOT_FOUND";
    public const string Conflict = "CONFLICT";
    public const string ValidationFailed = "VALIDATION_FAILED";
}
