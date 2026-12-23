namespace Orchestra.Component.HttpFoundation;

public class Response
{
    public string Content { get; set; }
    public int StatusCode { get; set; }
    public ParameterBag Headers { get; } = new();

    public Response(string content = "", int statusCode = 200, IDictionary<string, object?>? headers = null)
    {
        Content = content;
        StatusCode = statusCode;

        if (headers is not null)
        {
            foreach (var (key, value) in headers)
                Headers.Set(key, value);
        }

        if (!Headers.Has("Content-Type"))
            Headers.Set("Content-Type", "text/plain; charset=utf-8");
    }
}