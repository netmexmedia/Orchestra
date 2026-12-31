using Orchestra.Contracts.HttpClient.Exception;

namespace Orchestra.Component.HttpClient.Exception;

public sealed class TimeoutException : System.Exception, ITransportException
{
    public TimeoutException(string message, System.Exception? innerException = null)
        : base(message, innerException)
    {
    }
}