using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Core;

public sealed class SecurityContext(RoleHierarchy? hierarchy = null)
{
    public IUser? User { get; set; }

    public IUser? CurrentUser
    {
        get => User;
        set => User = value;
    }

    public bool IsGranted(string role)
    {
        if (User is null)
            return false;

        if (hierarchy is not null)
            return hierarchy.GetReachableRoles(User.Roles).Contains(role);

        return User.Roles.Contains(role, StringComparer.OrdinalIgnoreCase);
    }
}