namespace Orchestra.Component.Routing.Exception;

public class ResourceNotFoundException(string message)
    : System.Exception(message), IRoutingException;