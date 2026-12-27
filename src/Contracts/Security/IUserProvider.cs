namespace Orchestra.Contracts.Security;

public interface IUserProvider
{
    Task<IUser?> LoadUserByIdentifierAsync(string identifier, CancellationToken cancellationToken = default);
    Task<IUser> RefreshUserAsync(IUser user, CancellationToken cancellationToken = default);
    bool SupportsClass(Type userType);
}