using Orchestra.Component.Security.Authorization;
using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Core;

public sealed class SecurityContext(
    RoleHierarchy? hierarchy = null,
    AccessDecisionManager? decisionManager = null)
{
    public IUser? User { get; set; }

    public IUser? CurrentUser
    {
        get => User;
        set => User = value;
    }

    public bool IsGranted(string attribute, object? subject = null)
    {
        if (decisionManager is not null)
            return decisionManager.Decide(User, [attribute], subject);

        if (string.Equals(attribute, SecurityKeys.PublicAccess, StringComparison.OrdinalIgnoreCase))
            return true;

        if (User is null)
            return false;

        if (string.Equals(attribute, SecurityKeys.IsAuthenticatedFully, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(attribute, SecurityKeys.IsAuthenticatedRemembered, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (hierarchy is not null)
            return hierarchy.GetReachableRoles(User.Roles).Contains(attribute);

        return User.Roles.Contains(attribute, StringComparer.OrdinalIgnoreCase);
    }
}