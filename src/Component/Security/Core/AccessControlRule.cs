using System.Text.RegularExpressions;

namespace Orchestra.Component.Security.Core;

public sealed record AccessControlRule(
    Regex PathPattern,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string>? Methods = null,
    string? HostPattern = null)
{
    public AccessControlRule(
        string pathPattern,
        IReadOnlyList<string> roles,
        IReadOnlyList<string>? methods = null,
        string? hostPattern = null)
        : this(
            new Regex(pathPattern, RegexOptions.Compiled | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)),
            roles,
            methods,
            hostPattern)
    {
    }
}