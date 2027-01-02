using System.Collections.Concurrent;
using Orchestra.Contracts.Security;
using Orchestra.Contracts.Security.Exception;

namespace Orchestra.Component.Security.User;

public sealed class InMemoryUserProvider : IUserProvider, IPasswordUpgrader
{
    private readonly ConcurrentDictionary<string, IUser> _users = new(StringComparer.OrdinalIgnoreCase);

    public InMemoryUserProvider(IEnumerable<IUser>? users = null)
    {
        if (users is not null)
        {
            foreach (var user in users)
                AddUser(user);
        }
    }

    public void AddUser(IUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        _users[user.UserIdentifier] = user;
    }

    public Task<IUser?> LoadUserByIdentifierAsync(string identifier, CancellationToken cancellationToken = default)
    {
        _users.TryGetValue(identifier, out var user);
        return Task.FromResult(user);
    }

    public Task<IUser> RefreshUserAsync(IUser user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (!_users.TryGetValue(user.UserIdentifier, out var refreshed))
            throw new UserNotFoundException($"User \"{user.UserIdentifier}\" could not be refreshed.")
            {
                UserIdentifier = user.UserIdentifier
            };

        return Task.FromResult(refreshed);
    }

    public bool SupportsClass(Type userType) => typeof(IUser).IsAssignableFrom(userType);

    public Task UpgradePasswordAsync(
        IPasswordAuthenticatedUser user,
        string newHashedPassword,
        CancellationToken cancellationToken = default)
    {
        if (user is InMemoryUser mutable)
        {
            mutable.Password = newHashedPassword;
        }

        return Task.CompletedTask;
    }
}