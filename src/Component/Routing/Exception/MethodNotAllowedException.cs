namespace Orchestra.Component.Routing.Exception;

public class MethodNotAllowedException(IReadOnlyCollection<string> allowedMethods, string message)
    : System.Exception(message), IRoutingException
{
    public IReadOnlyCollection<string> AllowedMethods { get; } = allowedMethods;
}