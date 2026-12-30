namespace Orchestra.Contracts.Security;

public interface IUserChecker
{
    void CheckPreAuth(IUser user);
    void CheckPostAuth(IUser user);
}