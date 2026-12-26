namespace Orchestra.Component.Security;

public static class SecurityKeys
{
    public const string UserAttribute = "_security_user";
    public const string SessionUser = "_security.user";
    public const string SessionUserId = "_security_user_id";

    public const int FirewallRequestPriority = 32;
    public const int FirewallControllerPriority = 16;
}