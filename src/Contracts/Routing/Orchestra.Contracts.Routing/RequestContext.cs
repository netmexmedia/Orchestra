namespace Orchestra.Contracts.Routing;

public class RequestContext
{
    private string _baseUrl = string.Empty;
    private string _pathInfo = "/";
    private string _method = "GET";
    private string _host = "localhost";
    private string _scheme = "http";
    private int _httpPort = 80;
    private int _httpsPort = 443;
    private string _queryString = string.Empty;
    private readonly Dictionary<string, object?> _parameters = new(StringComparer.OrdinalIgnoreCase);

    public RequestContext(
        string baseUrl = "",
        string method = "GET",
        string host = "localhost",
        string scheme = "http",
        int httpPort = 80,
        int httpsPort = 443,
        string pathInfo = "/",
        string queryString = "")
    {
        BaseUrl = baseUrl;
        Method = method;
        Host = host;
        Scheme = scheme;
        HttpPort = httpPort;
        HttpsPort = httpsPort;
        PathInfo = pathInfo;
        QueryString = queryString;
    }

    public string BaseUrl
    {
        get => _baseUrl;
        set => _baseUrl = value ?? string.Empty;
    }

    public string PathInfo
    {
        get => _pathInfo;
        set => _pathInfo = string.IsNullOrEmpty(value) ? "/" : value;
    }

    public string Method
    {
        get => _method;
        set => _method = string.IsNullOrWhiteSpace(value) ? "GET" : value.ToUpperInvariant();
    }

    public string Host
    {
        get => _host;
        set => _host = string.IsNullOrWhiteSpace(value) ? "localhost" : value.ToLowerInvariant();
    }

    public string Scheme
    {
        get => _scheme;
        set => _scheme = string.IsNullOrWhiteSpace(value) ? "http" : value.ToLowerInvariant();
    }

    public int HttpPort
    {
        get => _httpPort;
        set => _httpPort = value;
    }

    public int HttpsPort
    {
        get => _httpsPort;
        set => _httpsPort = value;
    }

    public string QueryString
    {
        get => _queryString;
        set => _queryString = value ?? string.Empty;
    }

    public IReadOnlyDictionary<string, object?> Parameters => _parameters;

    public RequestContext SetBaseUrl(string baseUrl) { BaseUrl = baseUrl; return this; }
    public RequestContext SetPathInfo(string pathInfo) { PathInfo = pathInfo; return this; }
    public RequestContext SetMethod(string method) { Method = method; return this; }
    public RequestContext SetHost(string host) { Host = host; return this; }
    public RequestContext SetScheme(string scheme) { Scheme = scheme; return this; }
    public RequestContext SetHttpPort(int port) { HttpPort = port; return this; }
    public RequestContext SetHttpsPort(int port) { HttpsPort = port; return this; }
    public RequestContext SetQueryString(string queryString) { QueryString = queryString; return this; }

    public RequestContext SetParameter(string name, object? value)
    {
        _parameters[name] = value;
        return this;
    }

    public bool HasParameter(string name) => _parameters.ContainsKey(name);

    public object? GetParameter(string name) => _parameters.GetValueOrDefault(name);
}
