using Orchestra.Component.Routing.Exception;

namespace Orchestra.Component.Routing.Matcher;

public class UrlMatcher(RouteCollection routes)
{
    public Dictionary<string, object?> Match(string pathInfo, string httpMethod = RoutingKeys.DefaultMethod)
    {
        var normalizedPath = "/" + pathInfo.Trim('/');
        var normalizedMethod = httpMethod.ToUpperInvariant();
        var allowedMethods = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var route in routes.All())
        {
            var match = route.CompiledRegex.Match(normalizedPath);
            if (!match.Success)
                continue;

            if (route.Methods.Count > 0 && !route.Methods.Contains(normalizedMethod))
            {
                foreach (var m in route.Methods)
                    allowedMethods.Add(m);
                continue;
            }

            var attributes = new Dictionary<string, object?>(route.Defaults)
            {
                [RoutingKeys.RouteAttribute] = route.Name
            };

            foreach (var varName in route.VariableNames)
            {
                if (match.Groups[varName].Success)
                {
                    attributes[varName] = match.Groups[varName].Value;
                }
            }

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
}