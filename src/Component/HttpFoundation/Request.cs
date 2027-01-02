using Orchestra.Component.HttpFoundation.Session;

namespace Orchestra.Component.HttpFoundation;

public class Request
{
    public string Method { get; init; } = HttpMethods.Get;
    public string PathInfo { get; init; } = "/";
    public string RequestUri { get; init; } = "/";
    public string Scheme { get; init; } = "http";
    public string Host { get; init; } = "localhost";
    public string Content { get; init; } = string.Empty;
    public string? ClientIp { get; init; }

    public InputBag Query { get; init; } = new();         // $_GET
    public InputBag Post { get; init; } = new();          // $_POST
    public FileBag Files { get; init; } = new();          // $_FILES
    public InputBag Cookies { get; init; } = new();       // $_COOKIE
    public HeaderBag Headers { get; init; } = new();      // HTTP Headers
    public ServerBag Server { get; init; } = new();       // $_SERVER
    public ParameterBag Attributes { get; } = new();      // $request->attributes

    public ISession? Session { get; set; }
    public bool HasSession => Session is not null;

    public bool IsSecure => Scheme.Equals("https", StringComparison.OrdinalIgnoreCase);

    public string GetContentType() => Headers.Get<string>(HttpHeaders.ContentType) ?? string.Empty;

    public bool IsMethod(string method)
        => Method.Equals(method, StringComparison.OrdinalIgnoreCase);

    public bool IsMethodSafe()
        => IsMethod(HttpMethods.Get) || IsMethod(HttpMethods.Head) || IsMethod(HttpMethods.Options) || IsMethod("TRACE");

    public bool IsMethodIdempotent()
        => IsMethodSafe() || IsMethod(HttpMethods.Put) || IsMethod(HttpMethods.Delete);

    public bool IsXmlHttpRequest()
        => string.Equals(
            Headers.Get<string>(HttpHeaders.XRequestedWith),
            HttpHeaders.XmlHttpRequestValue,
            StringComparison.OrdinalIgnoreCase);

    public bool IsFromTrustedProxy(IEnumerable<string> trustedProxies)
        => !string.IsNullOrWhiteSpace(ClientIp) && IpUtils.CheckIp(ClientIp, trustedProxies);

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
        var bestSpecificity = -1;

        foreach (var candidate in supported)
        {
            var matchingItem = acceptable
                .Where(a => a.Matches(candidate))
                .OrderByDescending(a => a.Specificity)
                .ThenByDescending(a => a.Quality)
                .FirstOrDefault();

            if (matchingItem is not null &&
                (matchingItem.Quality > bestScore ||
                 (Math.Abs(matchingItem.Quality - bestScore) < 1e-9 && matchingItem.Specificity > bestSpecificity)))
            {
                bestScore = matchingItem.Quality;
                bestSpecificity = matchingItem.Specificity;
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
        string content = "",
        IDictionary<string, object?>? cookies = null,
        IDictionary<string, object?>? files = null,
        IDictionary<string, object?>? server = null)
    {
        var normalizedPath = string.IsNullOrEmpty(pathInfo) ? "/" : pathInfo;
        return new Request
        {
            PathInfo = normalizedPath,
            RequestUri = normalizedPath,
            Method = method,
            Query = new InputBag(query),
            Post = new InputBag(post),
            Headers = new HeaderBag(headers),
            Cookies = new InputBag(cookies),
            Files = new FileBag(files),
            Server = new ServerBag(server),
            Content = content
        };
    }
}
