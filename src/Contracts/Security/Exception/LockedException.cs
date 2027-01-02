namespace Orchestra.Contracts.Security.Exception;

public class LockedException(
    IUser user,
    string message = "User account is locked.",
    System.Exception? innerException = null) : AccountStatusException(user, message, innerException)
{
    public override string MessageKey => "Account is locked.";
}