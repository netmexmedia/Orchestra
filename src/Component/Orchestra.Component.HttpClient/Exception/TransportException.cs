using Orchestra.Contracts.HttpClient.Exception;

namespace Orchestra.Component.HttpClient.Exception;

public sealed class TransportException : System.Exception, ITransportException
{
    public TransportException(string message, System.Exception? innerException = null)
        : base(message, innerException)
    {
    }
}