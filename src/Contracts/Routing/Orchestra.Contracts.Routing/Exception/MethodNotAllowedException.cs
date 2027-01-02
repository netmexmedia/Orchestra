namespace Orchestra.Contracts.Routing.Exception;

public class MethodNotAllowedException(
    IEnumerable<string> allowedMethods,
    string message,
    System.Exception? innerException = null)
    : System.Exception(message, innerException), IRoutingException
{
    public IReadOnlyList<string> AllowedMethods { get; } = allowedMethods
        .Select(m => m.ToUpperInvariant())
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray();
}