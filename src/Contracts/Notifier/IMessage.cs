namespace Orchestra.Contracts.Notifier;

public interface IMessage
{
    string Subject { get; }
    string? RecipientId { get; }
    string? Transport { get; }
    IMessageOptions? Options { get; }
}