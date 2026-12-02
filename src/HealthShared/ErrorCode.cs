namespace HealthShared
{
    public enum ErrorCode
    {
        Success = 200,
        BadRequest = 400,
        Unauthorized = 401,
        Forbidden = 403,
        NotFound = 404,
        Conflict = 409,
        PayloadTooLarge = 413,
        Locked = 423,
        TooManyRequests = 429,
        InternalServerError = 500
    }
}
