namespace Orchestra.Contracts.Notifier;

public sealed class NoRecipient : IRecipient
{
    public static NoRecipient Instance { get; } = new();

    private NoRecipient()
    {
    }
}