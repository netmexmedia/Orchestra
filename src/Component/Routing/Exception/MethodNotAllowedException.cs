namespace Orchestra.Component.Routing.Exception;

public class MethodNotAllowedException(IReadOnlyCollection<string> allowedMethods, string message)
    : System.Exception(message)
{
    public IReadOnlyCollection<string> AllowedMethods { get; } = allowedMethods;
}