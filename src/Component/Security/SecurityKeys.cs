namespace Orchestra.Component.Security;

public static class SecurityKeys
{
    public const string UserAttribute = "_security_user";
    public const string TokenAttribute = "_security_token";
    public const string SessionUser = "_security.user";
    public const string SessionToken = "_security.token";
    public const string SessionUserId = "_security_user_id";
    public const string CsrfSessionPrefix = "_csrf/";

    public const string PublicAccess = "PUBLIC_ACCESS";
    public const string IsAuthenticatedFully = "IS_AUTHENTICATED_FULLY";
    public const string IsAuthenticatedRemembered = "IS_AUTHENTICATED_REMEMBERED";
    public const string IsAuthenticated = "IS_AUTHENTICATED";
    public const string RolePrefix = "ROLE_";

    public const int FirewallRequestPriority = 32;
    public const int FirewallControllerPriority = 16;
    public const int FirewallExceptionPriority = -64;
}