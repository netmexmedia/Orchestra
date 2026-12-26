namespace Orchestra.Component.HttpFoundation;

public class Response
{
    public string Content { get; set; }
    public int StatusCode { get; set; }
    public ParameterBag Headers { get; } = new();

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
}