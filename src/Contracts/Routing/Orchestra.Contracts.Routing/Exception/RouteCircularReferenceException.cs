namespace Orchestra.Contracts.Routing.Exception;

public class RouteCircularReferenceException(string resource, string message)
    : System.Exception(message), IRoutingException
{
    public string Resource { get; } = resource;
}