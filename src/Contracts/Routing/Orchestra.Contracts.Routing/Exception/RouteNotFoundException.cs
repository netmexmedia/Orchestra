namespace Orchestra.Contracts.Routing.Exception;

public class RouteNotFoundException(string routeName, string message, System.Exception? innerException = null)
    : System.Exception(message, innerException), IRoutingException
{
    public string RouteName { get; } = routeName;
}