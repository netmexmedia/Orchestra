namespace Orchestra.Contracts.Security.Exception;

public class CustomUserMessageAuthenticationException(
    string message,
    IReadOnlyDictionary<string, object?>? messageData = null,
    System.Exception? innerException = null) : AuthenticationException(message, innerException)
{
    public override string MessageKey => Message;
    public override IReadOnlyDictionary<string, object?> MessageData { get; } =
        messageData ?? new Dictionary<string, object?>();
}