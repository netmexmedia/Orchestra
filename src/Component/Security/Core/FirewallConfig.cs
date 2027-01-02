using System.Text.RegularExpressions;

namespace Orchestra.Component.Security.Core;

public sealed record FirewallConfig(
    string Name,
    Regex Pattern,
    bool SecurityEnabled = true,
    bool Stateless = false,
    string? LogoutPath = null)
{
    public FirewallConfig(
        string name,
        string pattern,
        bool securityEnabled = true,
        bool stateless = false,
        string? logoutPath = null)
        : this(
            name,
            new Regex(pattern, RegexOptions.Compiled | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)),
            securityEnabled,
            stateless,
            logoutPath)
    {
    }
}