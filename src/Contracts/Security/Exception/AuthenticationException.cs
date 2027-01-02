namespace Orchestra.Contracts.Security.Exception;

public class AuthenticationException(
    string message = "Authentication required.",
    System.Exception? innerException = null) : System.Exception(message, innerException), ISecurityException
{
    public virtual string MessageKey => "An authentication exception occurred.";
    public virtual IReadOnlyDictionary<string, object?> MessageData { get; } = new Dictionary<string, object?>();
}