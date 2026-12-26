namespace Orchestra.Component.Routing;

public static class RoutingKeys
{
    public const string RouteAttribute = "_route";
    public const string ControllerAttribute = "_controller";

    public const string DefaultMethod = "GET";
    public const string DefaultPlaceholderPattern = "[^/]+";

    public const string RoutesFile = "routes.yaml";
    public const string RoutesEnvFilePattern = "routes_{0}.yaml";
    public const string ControllerSeparator = "::";

    public const string PathKey = "path";
    public const string ControllerKey = "controller";
    public const string MethodsKey = "methods";
    public const string RequirementsKey = "requirements";
}