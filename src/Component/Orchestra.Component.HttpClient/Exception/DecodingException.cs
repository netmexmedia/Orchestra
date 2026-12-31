using Orchestra.Contracts.HttpClient.Exception;

namespace Orchestra.Component.HttpClient.Exception;

public sealed class DecodingException : System.Exception, IDecodingException
{
    public DecodingException(string message, System.Exception? innerException = null)
        : base(message, innerException)
    {
    }
}