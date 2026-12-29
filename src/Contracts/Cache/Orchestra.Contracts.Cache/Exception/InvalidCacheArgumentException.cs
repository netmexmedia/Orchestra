namespace Orchestra.Contracts.Cache.Exception;

public class InvalidCacheArgumentException : CacheException
{
    public InvalidCacheArgumentException(string message)
        : base(message)
    {
    }

    public InvalidCacheArgumentException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}