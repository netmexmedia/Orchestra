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