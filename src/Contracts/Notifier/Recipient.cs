namespace Orchestra.Contracts.Notifier;

public record Recipient(string Email, string? Phone = null) : IEmailRecipient, ISmsRecipient
{
    string IEmailRecipient.Email => Email;
    string ISmsRecipient.Phone => Phone ?? string.Empty;

    public static Recipient FromEmail(string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        return new Recipient(email);
    }

    public static Recipient FromPhone(string phone)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(phone);
        return new Recipient(string.Empty, phone);
    }
}