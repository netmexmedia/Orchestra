namespace Orchestra.Contracts.Security;

public interface IVoter
{
    VoteResult Vote(IUser? user, object? subject, IEnumerable<string> attributes);
}