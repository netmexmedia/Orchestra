using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Authorization;

public sealed class AccessDecisionManager(
    IEnumerable<IVoter> voters,
    AccessDecisionStrategy strategy = AccessDecisionStrategy.Affirmative,
    bool allowIfAllAbstainDecisions = false)
{
    private readonly IReadOnlyList<IVoter> _voters = voters.ToList();

    public bool Decide(IUser? user, IEnumerable<string> attributes, object? subject = null)
    {
        var attributeList = attributes as IReadOnlyList<string> ?? attributes.ToList();
        if (attributeList.Count == 0)
            return true;

        return strategy switch
        {
            AccessDecisionStrategy.Affirmative => DecideAffirmative(user, attributeList, subject),
            AccessDecisionStrategy.Consensus => DecideConsensus(user, attributeList, subject),
            AccessDecisionStrategy.Unanimous => DecideUnanimous(user, attributeList, subject),
            _ => DecideAffirmative(user, attributeList, subject)
        };
    }

    private bool DecideAffirmative(IUser? user, IReadOnlyList<string> attributes, object? subject)
    {
        var denyCount = 0;

        foreach (var voter in _voters)
        {
            var result = voter.Vote(user, subject, attributes);
            if (result == VoteResult.Granted)
                return true;

            if (result == VoteResult.Denied)
                denyCount++;
        }

        return denyCount == 0 && allowIfAllAbstainDecisions;
    }

    private bool DecideConsensus(IUser? user, IReadOnlyList<string> attributes, object? subject)
    {
        var grantCount = 0;
        var denyCount = 0;

        foreach (var voter in _voters)
        {
            var result = voter.Vote(user, subject, attributes);
            if (result == VoteResult.Granted)
                grantCount++;
            else if (result == VoteResult.Denied)
                denyCount++;
        }

        if (grantCount > denyCount)
            return true;

        if (denyCount > grantCount)
            return false;

        return grantCount > 0 || allowIfAllAbstainDecisions;
    }

    private bool DecideUnanimous(IUser? user, IReadOnlyList<string> attributes, object? subject)
    {
        var grantCount = 0;

        foreach (var attribute in attributes)
        {
            foreach (var voter in _voters)
            {
                var result = voter.Vote(user, subject, [attribute]);
                if (result == VoteResult.Denied)
                    return false;

                if (result == VoteResult.Granted)
                    grantCount++;
            }
        }

        return grantCount > 0 || allowIfAllAbstainDecisions;
    }
}
