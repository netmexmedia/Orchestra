using Orchestra.Component.Security.Core;
using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Authorization;

public sealed class RoleVoter(RoleHierarchy? hierarchy = null) : IVoter
{
    public VoteResult Vote(IUser? user, object? subject, IEnumerable<string> attributes)
    {
        var result = VoteResult.Abstain;

        foreach (var attribute in attributes)
        {
            if (string.Equals(attribute, SecurityKeys.PublicAccess, StringComparison.OrdinalIgnoreCase))
                return VoteResult.Granted;

            if (string.Equals(attribute, SecurityKeys.IsAuthenticatedFully, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(attribute, SecurityKeys.IsAuthenticatedRemembered, StringComparison.OrdinalIgnoreCase))
            {
                result = VoteResult.Denied;
                if (user is not null)
                    return VoteResult.Granted;
                continue;
            }

            if (!attribute.StartsWith(SecurityKeys.RolePrefix, StringComparison.OrdinalIgnoreCase))
                continue;

            result = VoteResult.Denied;
            if (user is null)
                continue;

            var effectiveRoles = hierarchy is not null
                ? hierarchy.GetReachableRoles(user.Roles)
                : new HashSet<string>(user.Roles, StringComparer.OrdinalIgnoreCase);

            if (effectiveRoles.Contains(attribute))
                return VoteResult.Granted;
        }

        return result;
    }
}