using Microsoft.AspNetCore.Http;
using Orchestra.Component.HttpFoundation;

namespace Orchestra.Bridge.Kestrel;

public static class KestrelHttpFoundationBridge
{
    public static async Task<Request> ToOrchestraRequestAsync(HttpContext httpContext, CancellationToken cancellationToken = default)
    {
        var queryDict = httpContext.Request.Query
            .ToDictionary(k => k.Key, v => (object?)v.Value.ToString());

        var headerDict = httpContext.Request.Headers
            .ToDictionary(k => k.Key, v => (object?)v.Value.ToString());

        var cookieDict = httpContext.Request.Cookies
            .ToDictionary(k => k.Key, v => (object?)v.Value);

        var postDict = new Dictionary<string, object?>();
        var fileDict = new Dictionary<string, object?>();
        var bodyContent = string.Empty;

        if (httpContext.Request.HasFormContentType)
        {
            var form = await httpContext.Request.ReadFormAsync(cancellationToken);

            foreach (var field in form)
                postDict[field.Key] = field.Value.ToString();

            foreach (var formFile in form.Files)
            {
                fileDict[formFile.Name] = new UploadedFile(
                    formFile.FileName,
                    formFile.ContentType,
                    formFile.Length,
                    formFile.OpenReadStream);
            }
        }
        else
        {
            using var reader = new StreamReader(httpContext.Request.Body);
            bodyContent = await reader.ReadToEndAsync(cancellationToken);
        }

        return new Request
        {
            Method = httpContext.Request.Method.ToUpperInvariant(),
            PathInfo = httpContext.Request.Path.Value ?? "/",
            Content = bodyContent,
            Query = new ParameterBag(queryDict),
            Post = new ParameterBag(postDict),
            Files = new ParameterBag(fileDict),
            Cookies = new ParameterBag(cookieDict),
            Headers = new ParameterBag(headerDict)
        };
    }

    public static async Task WriteOrchestraResponseAsync(HttpContext httpContext, Response response, CancellationToken cancellationToken = default)
    {
        httpContext.Response.StatusCode = response.StatusCode;

        foreach (var (key, value) in response.Headers.All())
        {
            if (value is null) continue;

            if (key.Equals("Set-Cookie", StringComparison.OrdinalIgnoreCase))
                httpContext.Response.Headers.Append(key, value.ToString());
            else
                httpContext.Response.Headers[key] = value.ToString();
        }

        // HTTP 204, 205, and 304 responses must never write a response body in Kestrel
        if (response.StatusCode is not (204 or 205 or 304) && !string.IsNullOrEmpty(response.Content))
        {
            await httpContext.Response.WriteAsync(response.Content, cancellationToken);
        }
    }
}
