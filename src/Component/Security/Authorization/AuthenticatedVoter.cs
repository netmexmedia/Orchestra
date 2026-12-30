using Orchestra.Component.Security.Authentication.Token;
using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Authorization;

public sealed class AuthenticatedVoter : IVoter
{
    public VoteResult Vote(IUser? user, object? subject, IEnumerable<string> attributes)
        => Vote(user, subject, attributes, token: null);

    public VoteResult Vote(IUser? user, object? subject, IEnumerable<string> attributes, IToken? token)
    {
        var result = VoteResult.Abstain;

        foreach (var attribute in attributes)
        {
            if (string.Equals(attribute, SecurityKeys.PublicAccess, StringComparison.OrdinalIgnoreCase))
                return VoteResult.Granted;

            if (string.Equals(attribute, SecurityKeys.IsAuthenticatedFully, StringComparison.OrdinalIgnoreCase))
            {
                result = VoteResult.Denied;
                if (user is not null && token is not RememberMeToken)
                    return VoteResult.Granted;
                continue;
            }

            if (string.Equals(attribute, SecurityKeys.IsAuthenticatedRemembered, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(attribute, SecurityKeys.IsAuthenticated, StringComparison.OrdinalIgnoreCase))
            {
                result = VoteResult.Denied;
                if (user is not null)
                    return VoteResult.Granted;
            }
        }

        return result;
    }
}