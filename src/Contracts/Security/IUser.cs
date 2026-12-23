namespace Orchestra.Contracts.Security;

public interface IUser
{
    string UserIdentifier { get; }
    IReadOnlyList<string> Roles { get; }
}