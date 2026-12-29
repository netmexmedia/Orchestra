namespace Orchestra.Contracts.Cache.Exception;


public class CacheException : System.Exception
{
    public CacheException(string message)
        : base(message)
    {
    }

    public CacheException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}