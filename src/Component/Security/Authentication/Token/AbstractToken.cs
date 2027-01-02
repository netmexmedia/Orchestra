using System.Collections.Concurrent;
using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Authentication.Token;

public abstract class AbstractToken : IToken
{
    private readonly ConcurrentDictionary<string, object?> _attributes = new(StringComparer.Ordinal);

    protected AbstractToken(IUser? user, string firewallName, IEnumerable<string>? roles = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(firewallName);
        User = user;
        FirewallName = firewallName;
        RoleNames = roles is not null
            ? roles.ToArray()
            : user?.Roles ?? [];
    }

    public IUser? User { get; set; }
    public string FirewallName { get; }
    public IReadOnlyList<string> RoleNames { get; }
    public virtual bool IsAuthenticated => User is not null;
    public IDictionary<string, object?> Attributes => _attributes;

    public virtual void EraseCredentials()
    {
    }
}