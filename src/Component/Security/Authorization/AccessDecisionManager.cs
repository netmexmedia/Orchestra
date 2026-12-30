using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Authorization;

public sealed class AccessDecisionManager(
    IEnumerable<IVoter> voters,
    AccessDecisionStrategy strategy = AccessDecisionStrategy.Affirmative,
    bool allowIfAllAbstainDecisions = false)
{
    private readonly IReadOnlyList<IVoter> _voters = voters.ToList();

    public bool Decide(IUser? user, IEnumerable<string> attributes, object? subject = null, IToken? token = null)
    {
        var attributeList = attributes as IReadOnlyList<string> ?? attributes.ToList();
        if (attributeList.Count == 0)
            return true;

        return strategy switch
        {
            AccessDecisionStrategy.Affirmative => DecideAffirmative(user, attributeList, subject, token),
            AccessDecisionStrategy.Consensus => DecideConsensus(user, attributeList, subject, token),
            AccessDecisionStrategy.Unanimous => DecideUnanimous(user, attributeList, subject, token),
            _ => DecideAffirmative(user, attributeList, subject, token)
        };
    }

    private static VoteResult InvokeVoter(IVoter voter, IUser? user, object? subject, IReadOnlyList<string> attributes, IToken? token)
        => voter is AuthenticatedVoter authVoter
            ? authVoter.Vote(user, subject, attributes, token)
            : voter.Vote(user, subject, attributes);

    private bool DecideAffirmative(IUser? user, IReadOnlyList<string> attributes, object? subject, IToken? token)
    {
        var denyCount = 0;

        foreach (var voter in _voters)
        {
            var result = InvokeVoter(voter, user, subject, attributes, token);
            if (result == VoteResult.Granted)
                return true;

            if (result == VoteResult.Denied)
                denyCount++;
        }

        return denyCount == 0 && allowIfAllAbstainDecisions;
    }

    private bool DecideConsensus(IUser? user, IReadOnlyList<string> attributes, object? subject, IToken? token)
    {
        var grantCount = 0;
        var denyCount = 0;

        foreach (var voter in _voters)
        {
            var result = InvokeVoter(voter, user, subject, attributes, token);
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

    private bool DecideUnanimous(IUser? user, IReadOnlyList<string> attributes, object? subject, IToken? token)
    {
        foreach (var attribute in attributes)
        {
            var attributeGranted = false;

            foreach (var voter in _voters)
            {
                var result = InvokeVoter(voter, user, subject, [attribute], token);
                if (result == VoteResult.Denied)
                    return false;

                if (result == VoteResult.Granted)
                    attributeGranted = true;
            }

            if (!attributeGranted && !allowIfAllAbstainDecisions)
                return false;
        }

        return true;
    }
}
