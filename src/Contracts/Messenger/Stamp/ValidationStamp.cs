namespace Orchestra.Contracts.Messenger.Stamp;

public sealed record ValidationStamp(IReadOnlyList<string> Groups) : IStamp
{
    public ValidationStamp(params string[] groups)
        : this((IReadOnlyList<string>)groups)
    {
    }
}