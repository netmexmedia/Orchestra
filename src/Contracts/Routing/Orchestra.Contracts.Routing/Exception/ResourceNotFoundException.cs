namespace Orchestra.Contracts.Routing.Exception;

public class ResourceNotFoundException(string message, System.Exception? innerException = null)
    : System.Exception(message, innerException), IRoutingException;