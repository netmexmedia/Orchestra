using System.Text.Json;

namespace Orchestra.Component.HttpFoundation;

public class JsonResponse : Response
{
    private static readonly JsonSerializerOptions DefaultOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public JsonResponse(object? data = null, int statusCode = HttpStatusCodes.Ok, IDictionary<string, object?>? headers = null)
        : base(JsonSerializer.Serialize(data ?? new { }, DefaultOptions), statusCode, headers)
    {
        Headers.Set(HttpHeaders.ContentType, MediaTypes.ApplicationJsonUtf8);
    }
}