using Orchestra.Component.HttpFoundation.Session;

namespace Orchestra.Component.HttpFoundation;

public class Request
{
    public string Method { get; init; } = "GET";
    public string PathInfo { get; init; } = "/";
    public string Content { get; init; } = string.Empty;

    public ParameterBag Query { get; init; } = new();      // $_GET
    public ParameterBag Post { get; init; } = new();       // $_POST
    public ParameterBag Files { get; init; } = new();      // $_FILES
    public ParameterBag Cookies { get; init; } = new();    // $_COOKIE
    public ParameterBag Headers { get; init; } = new();    // HTTP Headers
    public ParameterBag Attributes { get; } = new();       // $request->attributes

    public ISession? Session { get; set; }

    public string GetContentType() => Headers.Get<string>("Content-Type") ?? string.Empty;

    public bool IsMethod(string method)
        => Method.Equals(method, StringComparison.OrdinalIgnoreCase);
}
