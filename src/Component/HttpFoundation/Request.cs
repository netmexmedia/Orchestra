using Orchestra.Component.HttpFoundation.Session;

namespace Orchestra.Component.HttpFoundation;

public class Request
{
    public string Method { get; init; } = HttpMethods.Get;
    public string PathInfo { get; init; } = "/";
    public string Content { get; init; } = string.Empty;
    public string? ClientIp { get; init; }

    public ParameterBag Query { get; init; } = new();      // $_GET
    public ParameterBag Post { get; init; } = new();       // $_POST
    public ParameterBag Files { get; init; } = new();      // $_FILES
    public ParameterBag Cookies { get; init; } = new();    // $_COOKIE
    public ParameterBag Headers { get; init; } = new();    // HTTP Headers
    public ParameterBag Attributes { get; } = new();       // $request->attributes

    public ISession? Session { get; set; }

    public string GetContentType() => Headers.Get<string>(HttpHeaders.ContentType) ?? string.Empty;

    public bool IsMethod(string method)
        => Method.Equals(method, StringComparison.OrdinalIgnoreCase);

    public bool IsXmlHttpRequest()
        => string.Equals(
            Headers.Get<string>(HttpHeaders.XRequestedWith),
            HttpHeaders.XmlHttpRequestValue,
            StringComparison.OrdinalIgnoreCase);

    public IReadOnlyList<AcceptHeaderItem> GetAcceptableContentTypes()
        => AcceptHeaderParser.Parse(Headers.Get<string>(HttpHeaders.Accept));

    public bool Accepts(string mimeType)
    {
        var acceptable = GetAcceptableContentTypes();
        if (acceptable.Count == 0)
            return true;

        return acceptable.Any(item => item.Matches(mimeType));
    }

    public string? GetPreferredFormat(IEnumerable<string> supportedMimeTypes)
    {
        var supported = supportedMimeTypes.ToList();
        if (supported.Count == 0)
            return null;

        var acceptable = GetAcceptableContentTypes();
        if (acceptable.Count == 0)
            return supported[0];

        string? bestMatch = null;
        var bestScore = -1.0;

        foreach (var candidate in supported)
        {
            var matchingItem = acceptable
                .Where(a => a.Matches(candidate))
                .OrderByDescending(a => a.Specificity)
                .ThenByDescending(a => a.Quality)
                .FirstOrDefault();

            if (matchingItem is not null && matchingItem.Quality > bestScore)
            {
                bestScore = matchingItem.Quality;
                bestMatch = candidate;
            }
        }

        return bestMatch;
    }

    public bool PrefersJson()
        => string.Equals(
            GetPreferredFormat(["application/json", "text/html"]),
            "application/json",
            StringComparison.OrdinalIgnoreCase);

    public static Request Create(
        string pathInfo,
        string method = HttpMethods.Get,
        IDictionary<string, object?>? query = null,
        IDictionary<string, object?>? post = null,
        IDictionary<string, object?>? headers = null,
        string content = "")
        => new()
        {
            PathInfo = string.IsNullOrEmpty(pathInfo) ? "/" : pathInfo,
            Method = method,
            Query = new ParameterBag(query),
            Post = new ParameterBag(post),
            Headers = new ParameterBag(headers),
            Content = content
        };
}
