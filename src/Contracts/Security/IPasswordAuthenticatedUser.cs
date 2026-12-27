namespace Orchestra.Contracts.Security;

public interface IPasswordAuthenticatedUser : IUser
{
    string? Password { get; }
}