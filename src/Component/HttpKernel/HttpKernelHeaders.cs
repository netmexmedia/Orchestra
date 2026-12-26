namespace Orchestra.Component.HttpKernel;

public static class HttpKernelHeaders
{
    public const string ETag = "ETag";
    public const string IfNoneMatch = "If-None-Match";
    public const string Allow = "Allow";
    public const string RetryAfter = "Retry-After";
    public const string ApiToken = "X-API-Token";
    public const string ForwardedFor = "X-Forwarded-For";
    public const string RateLimitLimit = "X-RateLimit-Limit";
    public const string RateLimitRemaining = "X-RateLimit-Remaining";
}