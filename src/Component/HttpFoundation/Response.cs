namespace Orchestra.Component.HttpFoundation;

public class Response
{
    private readonly List<Cookie> _cookies = [];

    public string Content { get; set; }
    public int StatusCode { get; set; }
    public ParameterBag Headers { get; } = new();
    public IReadOnlyList<Cookie> Cookies => _cookies;

    public bool IsSuccessful => StatusCode is >= 200 and < 300;
    public bool IsRedirection => StatusCode is >= 300 and < 400;
    public bool IsClientError => StatusCode is >= 400 and < 500;
    public bool IsServerError => StatusCode is >= 500 and < 600;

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
        if (_cookies.Count == 0)
        {
            Headers.Remove(HttpHeaders.SetCookie);
            return;
        }

        if (_cookies.Count == 1)
        {
            Headers.Set(HttpHeaders.SetCookie, _cookies[0].ToHeaderValue());
            return;
        }

        Headers.Set(HttpHeaders.SetCookie, string.Join("\n", _cookies.Select(c => c.ToHeaderValue())));
    }
}