namespace Orchestra.Contracts.Security.Exception;

public class UserNotFoundException(
    string message = "User could not be found.",
    System.Exception? innerException = null) : AuthenticationException(message, innerException)
{
    public string? UserIdentifier { get; init; }
    public override string MessageKey => "Username could not be found.";
}