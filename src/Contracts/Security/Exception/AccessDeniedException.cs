namespace Orchestra.Contracts.Security.Exception;

public class AccessDeniedException(
    string message = "Access Denied.",
    System.Exception? innerException = null) : System.Exception(message, innerException), ISecurityException
{
    public IReadOnlyList<string> Attributes { get; init; } = [];
    public object? Subject { get; init; }
}