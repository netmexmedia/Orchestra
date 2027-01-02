using Orchestra.Contracts.Security;
using Orchestra.Contracts.Security.Exception;

namespace Orchestra.Component.Security.User;

public sealed class InMemoryUserChecker(
    Func<IUser, bool>? isDisabled = null,
    Func<IUser, bool>? isLocked = null) : IUserChecker
{
    public void CheckPreAuth(IUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (isLocked?.Invoke(user) == true)
            throw new LockedException(user);

        if (isDisabled?.Invoke(user) == true)
            throw new DisabledException(user);
    }

    public void CheckPostAuth(IUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (isDisabled?.Invoke(user) == true)
            throw new DisabledException(user);
    }
}