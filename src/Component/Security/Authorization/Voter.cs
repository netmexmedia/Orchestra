using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Authorization;

public abstract class Voter<TSubject> : IVoter
{
    public VoteResult Vote(IUser? user, object? subject, IEnumerable<string> attributes)
    {
        var vote = VoteResult.Abstain;

        foreach (var attribute in attributes)
        {
            if (!Supports(attribute, subject))
                continue;

            vote = VoteResult.Denied;
            if (subject is TSubject typedSubject && VoteOnAttribute(attribute, typedSubject, user))
                return VoteResult.Granted;
        }

        return vote;
    }

    protected abstract bool Supports(string attribute, object? subject);

    protected abstract bool VoteOnAttribute(string attribute, TSubject subject, IUser? user);
}