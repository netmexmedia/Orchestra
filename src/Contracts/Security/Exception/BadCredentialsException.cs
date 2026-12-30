namespace Orchestra.Contracts.Security.Exception;

public class BadCredentialsException(
    string message = "Bad credentials.",
    System.Exception? innerException = null) : AuthenticationException(message, innerException)
{
    public override string MessageKey => "Invalid credentials.";
}