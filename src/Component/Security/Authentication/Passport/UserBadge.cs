using Orchestra.Contracts.Security;
using Orchestra.Contracts.Security.Exception;

namespace Orchestra.Component.Security.Authentication.Passport;

public sealed class UserBadge(
    string userIdentifier,
    Func<string, CancellationToken, Task<IUser?>>? userLoader = null) : IPassportBadge
{
    private IUser? _user;

    public string UserIdentifier { get; } = userIdentifier;
    public bool IsResolved => _user is not null;

    public async Task<IUser> GetUserAsync(IUserProvider? fallbackProvider = null, CancellationToken cancellationToken = default)
    {
        if (_user is not null)
            return _user;

        IUser? loaded = null;
        if (userLoader is not null)
            loaded = await userLoader(UserIdentifier, cancellationToken);
        else if (fallbackProvider is not null)
            loaded = await fallbackProvider.LoadUserByIdentifierAsync(UserIdentifier, cancellationToken);

        _user = loaded ?? throw new UserNotFoundException($"User \"{UserIdentifier}\" could not be found.")
        {
            UserIdentifier = UserIdentifier
        };

        return _user;
    }
}