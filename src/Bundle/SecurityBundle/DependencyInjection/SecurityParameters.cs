namespace Orchestra.Bundle.SecurityBundle.DependencyInjection;

public static class SecurityParameters
{
    public const string Alias = "security";

    public const string RoleHierarchyKey = "role_hierarchy";
    public const string FirewallsKey = "firewalls";
    public const string AccessControlKey = "access_control";
    public const string AccessDecisionManagerKey = "access_decision_manager";

    public const string PatternKey = "pattern";
    public const string SecurityKey = "security";
    public const string StatelessKey = "stateless";
    public const string PathKey = "path";
    public const string RolesKey = "roles";
    public const string StrategyKey = "strategy";
    public const string AllowIfAllAbstainKey = "allow_if_all_abstain";

    public const string DefaultPattern = "^/";
    public const string IsGrantedFunction = "is_granted";
}