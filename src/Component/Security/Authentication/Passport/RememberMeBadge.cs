namespace Orchestra.Component.Security.Authentication.Passport;

public sealed class RememberMeBadge(bool enabled = true) : IPassportBadge
{
    public bool IsEnabled { get; set; } = enabled;
    public bool IsResolved => true;
}