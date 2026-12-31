namespace Orchestra.Component.Lock;

public static class LockConstants
{
    public const int DefaultTtlSeconds = 30;
    public const int DefaultRetrySleepMilliseconds = 100;
    public const int DefaultMaxRetries = int.MaxValue;
}