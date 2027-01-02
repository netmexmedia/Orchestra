using System.Collections;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Orchestra.Contracts.Routing;
using Orchestra.Contracts.Routing.Exception;

namespace Orchestra.Component.Routing.Generator;

public sealed class UrlGenerator(RouteCollection routes, RequestContext? context = null) : IUrlGenerator
{
    public RequestContext Context { get; set; } = context ?? new RequestContext();

    public string Generate(
        string name,
        IDictionary<string, object?>? parameters = null,
        ReferenceType referenceType = ReferenceType.AbsolutePath)
    {
        var route = routes.Get(name)
                    ?? throw new RouteNotFoundException(
                        name,
                        $"Unable to generate a URL for the named route \"{name}\" as such route does not exist.");

        var compiled = route.Compile();

        var remaining = parameters is not null
            ? new Dictionary<string, object?>(parameters, StringComparer.Ordinal)
            : new Dictionary<string, object?>(StringComparer.Ordinal);

        foreach (var varName in compiled.Variables)
        {
            if (!remaining.ContainsKey(varName) && Context.HasParameter(varName))
            {
                remaining[varName] = Context.GetParameter(varName);
            }
        }

        var missing = new List<string>();
        foreach (var varName in compiled.Variables)
        {
            var hasParam = remaining.TryGetValue(varName, out var val) && val is not null;
            var hasDefault = route.Defaults.TryGetValue(varName, out var defVal) && defVal is not null;
            if (!hasParam && !hasDefault)
            {
                missing.Add(varName);
            }
        }

        if (missing.Count > 0)
        {
            throw new MissingMandatoryParametersException(
                name,
                missing,
                $"Some mandatory parameters are missing (\"{string.Join("\", \"", missing)}\") to generate a URL for route \"{name}\".");
        }

        var path = BuildFromTokens(name, route, compiled.Tokens, remaining, isHost: false);

        var targetHost = compiled.HostTokens.Count > 0
            ? BuildFromTokens(name, route, compiled.HostTokens, remaining, isHost: true)
            : Context.Host;

        var queryString = BuildQueryString(remaining);
        if (!string.IsNullOrEmpty(queryString))
        {
            path = $"{path}?{queryString}";
        }

        var pathWithBase = Context.BaseUrl + path;

        var targetScheme = Context.Scheme;
        var requiresAuthority = referenceType is ReferenceType.AbsoluteUrl or ReferenceType.NetworkPath;

        if (route.Schemes.Count > 0 && !route.Schemes.Contains(targetScheme, StringComparer.OrdinalIgnoreCase))
        {
            targetScheme = route.Schemes[0];
            requiresAuthority = true;
        }
        else if (!string.Equals(targetHost, Context.Host, StringComparison.OrdinalIgnoreCase))
        {
            requiresAuthority = true;
        }

        if (requiresAuthority)
        {
            var authority = FormatAuthority(targetScheme, targetHost);
            var prefix = referenceType == ReferenceType.NetworkPath && route.Schemes.Count == 0
                ? $"//{authority}"
                : $"{targetScheme}://{authority}";

            return prefix + pathWithBase;
        }

        if (referenceType == ReferenceType.RelativePath)
        {
            return GetRelativePath(Context.PathInfo, path);
        }

        return pathWithBase;
    }

    private static string BuildFromTokens(
        string routeName,
        Route route,
        IReadOnlyList<RouteToken> tokens,
        Dictionary<string, object?> remaining,
        bool isHost)
    {
        var resolvedValues = new string?[tokens.Count];
        var isDefaultMatch = new bool[tokens.Count];

        for (var i = 0; i < tokens.Count; i++)
        {
            var token = tokens[i];
            if (!token.IsVariable)
                continue;

            var hasParam = remaining.TryGetValue(token.Value, out var paramVal) && paramVal is not null;
            var hasDefault = route.Defaults.TryGetValue(token.Value, out var defaultVal) && defaultVal is not null;

            var chosen = hasParam ? paramVal : defaultVal;
            var formatted = FormatScalar(chosen!);

            if (token.Requirement is not null)
            {
                var checkRegex = new Regex($"^(?:{token.Requirement})$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
                if (!checkRegex.IsMatch(formatted))
                {
                    throw new InvalidParameterException(
                        routeName,
                        token.Value,
                        $"Parameter \"{token.Value}\" for route \"{routeName}\" must match \"{token.Requirement}\" (\"{formatted}\" given).");
                }
            }

            if (hasParam)
            {
                remaining.Remove(token.Value);
            }

            resolvedValues[i] = formatted;
            if (hasDefault && string.Equals(formatted, FormatScalar(defaultVal!), StringComparison.Ordinal))
            {
                isDefaultMatch[i] = true;
            }
        }

        var omit = new bool[tokens.Count];
        if (!isHost)
        {
            for (var i = tokens.Count - 1; i >= 0; i--)
            {
                var token = tokens[i];
                if (!token.IsVariable)
                    break;

                if (token.Prefix == "/" && isDefaultMatch[i])
                {
                    omit[i] = true;
                }
                else
                {
                    break;
                }
            }
        }

        var builder = new StringBuilder();
        for (var i = 0; i < tokens.Count; i++)
        {
            var token = tokens[i];
            if (!token.IsVariable)
            {
                builder.Append(token.Value);
                continue;
            }

            if (omit[i])
                continue;

            builder.Append(token.Prefix);
            builder.Append(isHost ? resolvedValues[i] : EncodeSegment(resolvedValues[i]!));
        }

        var result = builder.ToString();
        return !isHost && string.IsNullOrEmpty(result) ? "/" : result;
    }

    private string FormatAuthority(string scheme, string host)
    {
        if (string.Equals(scheme, "http", StringComparison.OrdinalIgnoreCase) && Context.HttpPort != 80)
        {
            return $"{host}:{Context.HttpPort}";
        }

        if (string.Equals(scheme, "https", StringComparison.OrdinalIgnoreCase) && Context.HttpsPort != 443)
        {
            return $"{host}:{Context.HttpsPort}";
        }

        return host;
    }

    private static string BuildQueryString(Dictionary<string, object?> remaining)
    {
        if (remaining.Count == 0)
            return string.Empty;

        var pairs = new List<string>();
        foreach (var (key, value) in remaining)
        {
            if (value is null)
                continue;

            if (value is not string && value is IEnumerable enumerable)
            {
                var encodedKey = Uri.EscapeDataString($"{key}[]");
                foreach (var item in enumerable)
                {
                    if (item is not null)
                    {
                        pairs.Add($"{encodedKey}={Uri.EscapeDataString(FormatScalar(item))}");
                    }
                }
            }
            else
            {
                pairs.Add($"{Uri.EscapeDataString(key)}={Uri.EscapeDataString(FormatScalar(value))}");
            }
        }

        return string.Join("&", pairs);
    }

    private static string EncodeSegment(string value) =>
        Uri.EscapeDataString(value).Replace("%2F", "/", StringComparison.OrdinalIgnoreCase);

    private static string FormatScalar(object value) =>
        Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;

    internal static string GetRelativePath(string basePath, string targetPath)
    {
        var queryIndex = targetPath.IndexOf('?');
        var query = queryIndex >= 0 ? targetPath[queryIndex..] : string.Empty;
        var cleanTarget = queryIndex >= 0 ? targetPath[..queryIndex] : targetPath;

        if (string.Equals(basePath, cleanTarget, StringComparison.Ordinal))
        {
            return query;
        }

        var sourceDirs = basePath.TrimStart('/').Split('/');
        var targetDirs = cleanTarget.TrimStart('/').Split('/');

        var sourceDirCount = Math.Max(0, sourceDirs.Length - 1);
        var targetDirCount = Math.Max(0, targetDirs.Length - 1);

        var common = 0;
        while (common < sourceDirCount &&
               common < targetDirCount &&
               string.Equals(sourceDirs[common], targetDirs[common], StringComparison.Ordinal))
        {
            common++;
        }

        var segments = new List<string>();
        for (var i = common; i < sourceDirCount; i++)
        {
            segments.Add("..");
        }

        for (var i = common; i < targetDirs.Length; i++)
        {
            segments.Add(targetDirs[i]);
        }

        var relative = string.Join("/", segments);
        return (string.IsNullOrEmpty(relative) ? "./" : relative) + query;
    }
}
