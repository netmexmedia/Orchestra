namespace Orchestra.Contracts.Routing.Exception;

public class InvalidParameterException(
    string routeName,
    string parameterName,
    string message,
    System.Exception? innerException = null)
    : System.Exception(message, innerException), IRoutingException
{
    public string RouteName { get; } = routeName;
    public string ParameterName { get; } = parameterName;
}