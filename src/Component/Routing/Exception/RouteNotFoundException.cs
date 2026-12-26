namespace Orchestra.Component.Routing.Exception;

public class RouteNotFoundException(string routeName, string message)
    : System.Exception(message), IRoutingException
{
    public string RouteName { get; } = routeName;
}