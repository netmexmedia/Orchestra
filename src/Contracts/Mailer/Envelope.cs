namespace Orchestra.Contracts.Mailer;

public sealed class Envelope
{
    private readonly List<Address> _recipients;

    public Address Sender { get; set; }
    public IReadOnlyList<Address> Recipients => _recipients;

    public Envelope(Address sender, IEnumerable<Address> recipients)
    {
        ArgumentNullException.ThrowIfNull(sender);
        ArgumentNullException.ThrowIfNull(recipients);

        var distinctRecipients = recipients
            .Where(static r => r is not null)
            .Distinct()
            .ToList();

        if (distinctRecipients.Count == 0)
        {
            throw new ArgumentException("An envelope must contain at least one recipient.", nameof(recipients));
        }

        Sender = sender;
        _recipients = distinctRecipients;
    }

    public static Envelope Create(Email email)
    {
        ArgumentNullException.ThrowIfNull(email);

        var sender = email.ReturnPathAddress
            ?? email.SenderAddress
            ?? (email.FromAddresses.Count > 0 ? email.FromAddresses[0] : null)
            ?? throw new InvalidOperationException("Cannot create an envelope from an email without a ReturnPath, Sender, or From address.");

        var recipients = email.ToRecipientAddresses
            .Concat(email.CcAddresses)
            .Concat(email.BccAddresses)
            .Distinct()
            .ToList();

        if (recipients.Count == 0)
        {
            throw new InvalidOperationException("Cannot create an envelope from an email without any To, Cc, or Bcc recipients.");
        }

        return new Envelope(sender, recipients);
    }

    public void SetRecipients(IEnumerable<Address> recipients)
    {
        ArgumentNullException.ThrowIfNull(recipients);
        var distinct = recipients.Where(static r => r is not null).Distinct().ToList();
        if (distinct.Count == 0)
        {
            throw new ArgumentException("An envelope must contain at least one recipient.", nameof(recipients));
        }

        _recipients.Clear();
        _recipients.AddRange(distinct);
    }
}
