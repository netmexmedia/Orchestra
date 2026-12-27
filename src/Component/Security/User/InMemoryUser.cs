using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.User;

public sealed class InMemoryUser(
    string userIdentifier,
    string? password = null,
    IReadOnlyList<string>? roles = null) : IPasswordAuthenticatedUser
{
    public string UserIdentifier { get; } = userIdentifier;
    public string? Password { get; set; } = password;
    public IReadOnlyList<string> Roles { get; } = roles ?? ["ROLE_USER"];
}