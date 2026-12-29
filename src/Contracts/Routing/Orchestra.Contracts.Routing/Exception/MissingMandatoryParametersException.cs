namespace Orchestra.Contracts.Routing.Exception;

public class MissingMandatoryParametersException(
    string routeName,
    IEnumerable<string> missingParameters,
    string message,
    System.Exception? innerException = null)
    : System.Exception(message, innerException), IRoutingException
{
    public string RouteName { get; } = routeName;
    public IReadOnlyList<string> MissingParameters { get; } = missingParameters.ToArray();
}