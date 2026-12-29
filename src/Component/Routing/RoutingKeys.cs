namespace Orchestra.Component.Routing;

public static class RoutingKeys
{
    public const string RouteAttribute = "_route";
    public const string ControllerAttribute = "_controller";
    public const string FormatAttribute = "_format";
    public const string LocaleAttribute = "_locale";

    public const string DefaultMethod = "GET";
    public const string DefaultPlaceholderPattern = "[^/]+";
    public const string DefaultHostPlaceholderPattern = "[^\\.]+";

    public const string RoutesFile = "routes.yaml";
    public const string RoutesEnvFilePattern = "routes_{0}.yaml";
    public const string ControllerSeparator = "::";

    public const string PathKey = "path";
    public const string ControllerKey = "controller";
    public const string MethodsKey = "methods";
    public const string RequirementsKey = "requirements";
    public const string DefaultsKey = "defaults";
    public const string HostKey = "host";
    public const string SchemesKey = "schemes";
    public const string OptionsKey = "options";
    public const string PriorityKey = "priority";
    public const string ResourceKey = "resource";
    public const string PrefixKey = "prefix";
    public const string NamePrefixKey = "name_prefix";
}