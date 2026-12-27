using System.Text;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpFoundation.Exception;
using Xunit;

namespace Orchestra.Tests.Component.HttpFoundation;

public class HttpFoundationParityTests
{
    [Fact]
    public void Cookie_SerializesAndParsesAllAttributes()
    {
        var expires = new DateTimeOffset(2027, 1, 15, 12, 0, 0, TimeSpan.Zero);
        var cookie = Cookie.Create(
            name: "session_id",
            value: "abc 123",
            expires: expires,
            path: "/admin",
            domain: "example.com",
            secure: true,
            httpOnly: true,
            sameSite: SameSiteMode.Strict,
            maxAge: TimeSpan.FromHours(2),
            partitioned: true);

        var header = cookie.ToHeaderValue();
        Assert.Contains("session_id=abc%20123", header);
        Assert.Contains("Path=/admin", header);
        Assert.Contains("Domain=example.com", header);
        Assert.Contains("Secure", header);
        Assert.Contains("HttpOnly", header);
        Assert.Contains("SameSite=Strict", header);
        Assert.Contains("Max-Age=7200", header);
        Assert.Contains("Partitioned", header);

        var parsed = Cookie.Parse(header);
        Assert.Equal("session_id", parsed.Name);
        Assert.Equal("abc 123", parsed.Value);
        Assert.Equal("/admin", parsed.Path);
        Assert.Equal("example.com", parsed.Domain);
        Assert.True(parsed.Secure);
        Assert.True(parsed.HttpOnly);
        Assert.Equal(SameSiteMode.Strict, parsed.SameSite);
        Assert.Equal(TimeSpan.FromHours(2), parsed.MaxAge);
        Assert.True(parsed.Partitioned);

        var response = new Response("ok");
        response.SetCookie(cookie);
        Assert.Single(response.Cookies);
        Assert.True(response.Headers.Has(HttpHeaders.SetCookie));

        response.RemoveCookie("session_id", "/admin", "example.com");
        Assert.Single(response.Cookies);
        Assert.Equal(TimeSpan.Zero, response.Cookies[0].MaxAge);
    }

    [Fact]
    public async Task BinaryFileResponse_SetsHeadersAndStreamsContent()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"orchestra_test_{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(tempFile, "{\"hello\":\"world\"}");

        try
        {
            var response = new BinaryFileResponse(tempFile, contentDisposition: ContentDisposition.Attachment, fileName: "export.json");
            Assert.Equal("application/json; charset=utf-8", response.Headers.Get<string>(HttpHeaders.ContentType));
            Assert.Contains("attachment; filename=\"export.json\"", response.Headers.Get<string>(HttpHeaders.ContentDisposition));
            Assert.True(response.Headers.Has(HttpHeaders.ETag));
            Assert.True(response.Headers.Has(HttpHeaders.LastModified));

            using var ms = new MemoryStream();
            await response.WriteToAsync(ms);
            Assert.Equal("{\"hello\":\"world\"}", Encoding.UTF8.GetString(ms.ToArray()));
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }

        Assert.Throws<FileNotFoundHttpFoundationException>(() => new BinaryFileResponse("/nonexistent/file.txt"));
    }

    [Fact]
    public async Task StreamedResponse_ExecutesCallbackOnce()
    {
        var callCount = 0;
        var response = new StreamedResponse(async (stream, ct) =>
        {
            callCount++;
            var bytes = Encoding.UTF8.GetBytes("chunk-1|chunk-2");
            await stream.WriteAsync(bytes, ct);
        });

        using var output = new MemoryStream();
        await response.SendContentAsync(output);
        await response.SendContentAsync(output); // Second call is a no-op

        Assert.Equal(1, callCount);
        Assert.True(response.IsSent);
        Assert.Equal("chunk-1|chunk-2", Encoding.UTF8.GetString(output.ToArray()));
    }

    [Fact]
    public void Request_ContentNegotiation_RespectsQualityAndWildcards()
    {
        var request = Request.Create(
            "/api/users",
            headers: new Dictionary<string, object?>
            {
                [HttpHeaders.Accept] = "text/html;q=0.8, application/json;q=0.95, */*;q=0.1"
            });

        var acceptable = request.GetAcceptableContentTypes();
        Assert.Equal("application/json", acceptable[0].MediaType);
        Assert.Equal(0.95, acceptable[0].Quality);
        Assert.Equal("text/html", acceptable[1].MediaType);

        Assert.True(request.Accepts("application/json"));
        Assert.True(request.Accepts("text/plain")); // Matches */*
        Assert.True(request.PrefersJson());
        Assert.Equal("application/json", request.GetPreferredFormat(["text/html", "application/json"]));
    }
}
