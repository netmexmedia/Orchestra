using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Security.Authorization;
using Orchestra.Component.Security.Core;
using Orchestra.Contracts.Security;

namespace Orchestra.Bundle.WebProfilerBundle.Collector;

public sealed class SecurityCollector(SecurityContext? securityContext = null, RoleHierarchy? roleHierarchy = null) : IDataCollector
{
    private Dictionary<string, object?> _data = new(StringComparer.Ordinal);

    public string Name => "security";
    public string Label => "Security";

    public void Collect(Request request, Response response, System.Exception? exception = null)
    {
        var user = request.Attributes.Get<IUser>(FirewallListener.UserAttributeKey)
                   ?? securityContext?.User;

        var directRoles = user?.Roles.ToList() ?? [];
        var effectiveRoles = user is not null && roleHierarchy is not null
            ? roleHierarchy.GetReachableRoles(user.Roles).ToList()
            : directRoles;

        _data = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["authenticated"] = user is not null,
            ["user_identifier"] = user?.UserIdentifier ?? "anon.",
            ["user_type"] = user?.GetType().Name ?? "None",
            ["roles"] = directRoles,
            ["effective_roles"] = effectiveRoles
        };
    }

    public IReadOnlyDictionary<string, object?> GetData() => _data;

    public void Reset() => _data = new Dictionary<string, object?>(StringComparer.Ordinal);
}