using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Exception;

public class NotifierTransportException(
    string message,
    System.Exception? innerException = null,
    IMessage? rejectedMessage = null,
    int? statusCode = null)
    : TransportException(message, rejectedMessage, statusCode, innerException);