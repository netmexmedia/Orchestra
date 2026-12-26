using System.Text.RegularExpressions;
using Orchestra.Component.Routing.Exception;

namespace Orchestra.Component.Routing.Generator;

public sealed partial class UrlGenerator(RouteCollection routes)
{
    [GeneratedRegex(@"\{([a-zA-Z_][a-zA-Z0-9_]*)(?:<[^>]+>)?\}")]
    private static partial Regex TokenRegex();

    public string Generate(string routeName, IDictionary<string, object?>? parameters = null)
    {
        var route = routes.Get(routeName)
                    ?? throw new RouteNotFoundException(routeName, $"Unable to generate a URL for the named route \"{routeName}\" as such route does not exist.");

        var remaining = parameters is not null
            ? new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        var path = TokenRegex().Replace(route.Path, match =>
        {
            var varName = match.Groups[1].Value;
            if (remaining.TryGetValue(varName, out var val) && val is not null)
            {
                remaining.Remove(varName);
                return Uri.EscapeDataString(val.ToString()!);
            }

            if (route.Defaults.TryGetValue(varName, out var defVal) && defVal is not null)
            {
                return Uri.EscapeDataString(defVal.ToString()!);
            }

            throw new RouteNotFoundException(
                routeName,
                $"Some mandatory parameters are missing (\"{varName}\") to generate a URL for route \"{routeName}\".");
        });

        if (remaining.Count == 0)
            return path;

        var queryPairs = remaining
            .Where(kv => kv.Value is not null)
            .Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value!.ToString()!)}");

        var queryString = string.Join("&", queryPairs);
        return string.IsNullOrEmpty(queryString) ? path : $"{path}?{queryString}";
    }
}