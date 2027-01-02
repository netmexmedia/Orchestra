namespace Orchestra.Contracts.Notifier;

public interface IMessageOptions
{
    string? RecipientId { get; }
    IReadOnlyDictionary<string, object?> ToDictionary();
}