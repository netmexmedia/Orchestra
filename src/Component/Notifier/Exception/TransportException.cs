using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Exception;

public class TransportException(
    string message,
    IMessage? rejectedMessage = null,
    int? statusCode = null,
    System.Exception? innerException = null)
    : NotifierException(message, innerException)
{
    public IMessage? RejectedMessage { get; } = rejectedMessage;
    public int? StatusCode { get; } = statusCode;
}