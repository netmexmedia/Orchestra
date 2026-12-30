namespace Orchestra.Contracts.Security.Exception;

public class DisabledException(
    IUser user,
    string message = "User account is disabled.",
    System.Exception? innerException = null) : AccountStatusException(user, message, innerException)
{
    public override string MessageKey => "Account is disabled.";
}