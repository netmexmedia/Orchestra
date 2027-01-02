namespace Orchestra.Contracts.Notifier;

public interface ISmsRecipient : IRecipient
{
    string Phone { get; }
}