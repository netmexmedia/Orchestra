using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Authentication.Token;

public sealed class RememberMeToken(IUser user, string firewallName, IEnumerable<string>? roles = null)
    : AbstractToken(user, firewallName, roles);