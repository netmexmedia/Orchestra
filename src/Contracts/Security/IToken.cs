namespace Orchestra.Contracts.Security;

public interface IToken
{
    IUser? User { get; set; }
    string FirewallName { get; }
    IReadOnlyList<string> RoleNames { get; }
    bool IsAuthenticated { get; }
    IDictionary<string, object?> Attributes { get; }
    void EraseCredentials();
}