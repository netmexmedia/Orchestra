namespace Orchestra.Contracts.Security.Exception;

public abstract class AccountStatusException(
    IUser user,
    string message = "User account is not valid.",
    System.Exception? innerException = null) : AuthenticationException(message, innerException)
{
    public IUser User { get; } = user;
}