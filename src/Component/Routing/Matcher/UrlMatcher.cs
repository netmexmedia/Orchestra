using System.Text.RegularExpressions;
using Orchestra.Contracts.Routing;
using Orchestra.Contracts.Routing.Exception;

namespace Orchestra.Component.Routing.Matcher;

public class UrlMatcher(RouteCollection routes, RequestContext? context = null) : IUrlMatcher
{
    public RequestContext Context { get; set; } = context ?? new RequestContext();

    public Dictionary<string, object?> Match(string pathInfo) =>
        Match(pathInfo, Context.Method);

    public Dictionary<string, object?> Match(string pathInfo, string httpMethod)
    {
        var normalizedPath = NormalizePathInfo(pathInfo);
        var normalizedMethod = string.IsNullOrWhiteSpace(httpMethod)
            ? RoutingKeys.DefaultMethod
            : httpMethod.Trim().ToUpperInvariant();

        var allowedMethods = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var route in routes.GetSortedRoutes())
        {
            var compiled = route.Compile();

            // Fast-path static prefix rejection
            if (!normalizedPath.StartsWith(compiled.StaticPrefix, StringComparison.Ordinal))
                continue;

            var pathMatch = compiled.Regex.Match(normalizedPath);
            if (!pathMatch.Success)
                continue;

            // Optional host matching
            Match? hostMatch = null;
            if (compiled.HostRegex is not null)
            {
                hostMatch = compiled.HostRegex.Match(Context.Host);
                if (!hostMatch.Success)
                    continue;
            }

            // Optional scheme filtering
            if (route.Schemes.Count > 0 && !route.Schemes.Contains(Context.Scheme, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            // HTTP method check (HEAD implicitly satisfies GET)
            if (route.Methods.Count > 0 && !IsMethodAllowed(route.Methods, normalizedMethod))
            {
                foreach (var m in route.Methods)
                    allowedMethods.Add(m);
                continue;
            }

            var attributes = new Dictionary<string, object?>(route.Defaults, StringComparer.Ordinal)
            {
                [RoutingKeys.RouteAttribute] = route.Name
            };

            if (hostMatch is not null)
            {
                ExtractVariables(hostMatch, compiled.HostVariables, attributes);
            }

            ExtractVariables(pathMatch, compiled.PathVariables, attributes);

            return attributes;
        }

        if (allowedMethods.Count > 0)
        {
            throw new MethodNotAllowedException(
                allowedMethods,
                $"No route found for \"{normalizedMethod} {normalizedPath}\": Method Not Allowed (Allow: {string.Join(", ", allowedMethods)}).");
        }

        throw new ResourceNotFoundException($"No route found for \"{normalizedMethod} {normalizedPath}\".");
    }

    private static bool IsMethodAllowed(IReadOnlyList<string> routeMethods, string requestMethod)
    {
        if (routeMethods.Contains(requestMethod, StringComparer.OrdinalIgnoreCase))
            return true;

        return string.Equals(requestMethod, "HEAD", StringComparison.OrdinalIgnoreCase)
               && routeMethods.Contains("GET", StringComparer.OrdinalIgnoreCase);
    }

    private static void ExtractVariables(
        Match match,
        IReadOnlyList<string> variables,
        Dictionary<string, object?> attributes)
    {
        foreach (var varName in variables)
        {
            var group = match.Groups[varName];
            if (group.Success)
            {
                attributes[varName] = group.Value;
            }
        }
    }

    private static string NormalizePathInfo(string pathInfo)
    {
        if (string.IsNullOrEmpty(pathInfo) || pathInfo == "/")
            return "/";

        return pathInfo.StartsWith('/') ? pathInfo : "/" + pathInfo;
    }
}
