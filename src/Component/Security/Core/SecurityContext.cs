using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Core;

public class SecurityContext
{
    private sealed class UserHolder
    {
        public IUser? User;
    }

    private static readonly AsyncLocal<UserHolder> CurrentHolder = new();

    public IUser? User
    {
        get => (CurrentHolder.Value ??= new UserHolder()).User;
        set => (CurrentHolder.Value ??= new UserHolder()).User = value;
    }

    public bool IsGranted(string role)
        => User is not null && User.Roles.Contains(role, StringComparer.OrdinalIgnoreCase);
}