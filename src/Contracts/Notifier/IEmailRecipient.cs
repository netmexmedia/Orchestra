namespace Orchestra.Contracts.Notifier;

public interface IEmailRecipient : IRecipient
{
    string Email { get; }
}