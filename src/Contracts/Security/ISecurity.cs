namespace Orchestra.Contracts.Security;

public interface ISecurity : IAuthorizationChecker
{
    IUser? User { get; }
    IToken? Token { get; }
}