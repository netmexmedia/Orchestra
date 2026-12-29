namespace Orchestra.Component.HttpFoundation;

public class Response
{
    private readonly List<Cookie> _cookies = [];

    public string Content { get; set; }
    public int StatusCode { get; set; }
    public string ProtocolVersion { get; set; } = "1.1";
    public string Charset { get; set; } = "utf-8";
    public HeaderBag Headers { get; } = new();
    public IReadOnlyList<Cookie> Cookies => _cookies;

    public bool IsInformational => StatusCode is >= 100 and < 200;
    public bool IsSuccessful => StatusCode is >= 200 and < 300;
    public bool IsRedirection => StatusCode is >= 300 and < 400;
    public bool IsClientError => StatusCode is >= 400 and < 500;
    public bool IsServerError => StatusCode is >= 500 and < 600;
    public bool IsEmpty => StatusCode is HttpStatusCodes.NoContent or HttpStatusCodes.NotModified;

    public Response(string content = "", int statusCode = HttpStatusCodes.Ok, IDictionary<string, object?>? headers = null)
    {
        Content = content;
        StatusCode = statusCode;

        if (headers is not null)
        {
            foreach (var (key, value) in headers)
                Headers.Set(key, value);
        }

        if (!Headers.Has(HttpHeaders.ContentType))
            Headers.Set(HttpHeaders.ContentType, MediaTypes.TextPlainUtf8);
    }

    public virtual Response Prepare(Request request)
    {
        if (IsInformational || IsEmpty)
        {
            Content = string.Empty;
            Headers.Remove(HttpHeaders.ContentType);
            Headers.Remove(HttpHeaders.ContentLength);
            return this;
        }

        var contentType = Headers.Get<string>(HttpHeaders.ContentType);
        if (!string.IsNullOrEmpty(contentType) &&
            contentType.StartsWith("text/", StringComparison.OrdinalIgnoreCase) &&
            !contentType.Contains("charset=", StringComparison.OrdinalIgnoreCase))
        {
            Headers.Set(HttpHeaders.ContentType, $"{contentType}; charset={Charset}");
        }

        if (request.IsMethod(HttpMethods.Head))
        {
            Content = string.Empty;
        }

        return this;
    }

    public void SetCookie(Cookie cookie)
    {
        _cookies.RemoveAll(c =>
            string.Equals(c.Name, cookie.Name, StringComparison.Ordinal) &&
            string.Equals(c.Path, cookie.Path, StringComparison.Ordinal) &&
            string.Equals(c.Domain, cookie.Domain, StringComparison.OrdinalIgnoreCase));

        _cookies.Add(cookie);
        SyncCookieHeaders();
    }

    public void RemoveCookie(string name, string path = "/", string? domain = null)
    {
        SetCookie(Cookie.Clear(name, path, domain));
    }

    private void SyncCookieHeaders()
    {
        Headers.Remove(HttpHeaders.SetCookie);
        foreach (var cookie in _cookies)
        {
            Headers.AddHeader(HttpHeaders.SetCookie, cookie.ToHeaderValue());
        }
    }
}
