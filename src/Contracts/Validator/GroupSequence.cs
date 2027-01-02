namespace Orchestra.Contracts.Validator;

public sealed class GroupSequence
{
    public IReadOnlyList<string> Groups { get; }

    public GroupSequence(params string[] groups)
    {
        ArgumentNullException.ThrowIfNull(groups);
        Groups = groups;
    }

    public GroupSequence(IEnumerable<string> groups)
    {
        ArgumentNullException.ThrowIfNull(groups);
        Groups = groups.ToArray();
    }
}