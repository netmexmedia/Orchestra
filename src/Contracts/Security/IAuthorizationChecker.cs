namespace Orchestra.Contracts.Security;

public interface IAuthorizationChecker
{
    bool IsGranted(string attribute, object? subject = null);
}