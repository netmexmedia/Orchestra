namespace Orchestra.Component.Workflow.Event;

public sealed record TransitionBlocker(
    string Message,
    string Code = TransitionBlocker.UnknownCode,
    IReadOnlyDictionary<string, object?>? Parameters = null)
{
    public const string BlockedByMarkingCode = "19beefc8-6b1e-4716-9d07-879e19d5c0b9";
    public const string BlockedByExpressionGuardListenerCode = "326a1e9c-0c12-11e8-ba89-0ed5f89f718b";
    public const string UnknownCode = "e8b5bbb9-5913-4b98-bfa6-65dbd228a82a";

    public static TransitionBlocker CreateBlockedByMarking(Contracts.Workflow.Marking marking)
    {
        var active = marking.Places.Count == 0
            ? "<none>"
            : string.Join(", ", marking.Places.Keys);

        return new TransitionBlocker(
            $"The marking does not enable the transition (current marking: {active}).",
            BlockedByMarkingCode);
    }

    public static TransitionBlocker CreateBlockedByExpressionGuardListener(string expression)
        => new($"The expression blocks the transition ({expression}).", BlockedByExpressionGuardListenerCode);

    public static TransitionBlocker CreateUnknown(string? message = null)
        => new(message ?? "The transition has been blocked by a guard listener.", UnknownCode);
}