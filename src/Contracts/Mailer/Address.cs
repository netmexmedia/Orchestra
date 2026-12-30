using System.Net.Mail;

namespace Orchestra.Contracts.Mailer;

public sealed class Address : IEquatable<Address>
{
    public string Email { get; }
    public string Name { get; }

    public Address(string address, string? name = null)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            throw new ArgumentException("Email address cannot be empty.", nameof(address));
        }

        var trimmed = address.Trim();
        try
        {
            var parsed = new MailAddress(trimmed);
            Email = parsed.Address;
            Name = !string.IsNullOrWhiteSpace(name)
                ? name.Trim()
                : parsed.DisplayName;
        }
        catch (FormatException ex)
        {
            throw new ArgumentException($"Invalid email address \"{address}\".", nameof(address), ex);
        }
    }

    public static Address Create(string addressOrNamedAddress) => new(addressOrNamedAddress);

    public static Address[] CreateArray(IEnumerable<string> addresses)
    {
        ArgumentNullException.ThrowIfNull(addresses);
        return [.. addresses.Select(Create)];
    }

    public string ToFormattedString() =>
        string.IsNullOrEmpty(Name)
            ? Email
            : $"\"{Name.Replace("\"", "\\\"")}\" <{Email}>";

    public override string ToString() => ToFormattedString();

    public bool Equals(Address? other)
    {
        if (other is null)
        {
            return false;
        }

        return string.Equals(Email, other.Email, StringComparison.OrdinalIgnoreCase);
    }

    public override bool Equals(object? obj) => obj is Address other && Equals(other);

    public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Email);

    public static implicit operator Address(string address) => new(address);
}