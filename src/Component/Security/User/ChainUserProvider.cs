using Orchestra.Contracts.Security;
using Orchestra.Contracts.Security.Exception;

namespace Orchestra.Component.Security.User;

public sealed class ChainUserProvider(IEnumerable<IUserProvider> providers) : IUserProvider
{
    private readonly IReadOnlyList<IUserProvider> _providers = providers.ToList();

    public async Task<IUser?> LoadUserByIdentifierAsync(string identifier, CancellationToken cancellationToken = default)
    {
        foreach (var provider in _providers)
        {
            var user = await provider.LoadUserByIdentifierAsync(identifier, cancellationToken);
            if (user is not null)
                return user;
        }

        return null;
    }

    public async Task<IUser> RefreshUserAsync(IUser user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        var userType = user.GetType();

        foreach (var provider in _providers)
        {
            if (!provider.SupportsClass(userType))
                continue;

            try
            {
                return await provider.RefreshUserAsync(user, cancellationToken);
            }
            catch (UserNotFoundException)
            {
            }
        }

        throw new UserNotFoundException($"User \"{user.UserIdentifier}\" could not be refreshed by any provider.")
        {
            UserIdentifier = user.UserIdentifier
        };
    }

    public bool SupportsClass(Type userType)
        => _providers.Any(p => p.SupportsClass(userType));
}