using System.Text;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpFoundation.Exception;
using Orchestra.Component.HttpFoundation.Session;
using Xunit;

namespace Orchestra.Tests.Component.HttpFoundation;

public class HttpFoundationTests : IDisposable
{
    private readonly string _tempDir;

    public HttpFoundationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"orchestra_http_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public void ParameterBag_IsCaseInsensitive_And_SupportsTypedAccessors()
    {
        var guid = Guid.NewGuid();
        var bag = new ParameterBag(new Dictionary<string, object?>
        {
            ["Page"] = "3",
            ["Active"] = "yes",
            ["Disabled"] = "0",
            ["Id"] = guid.ToString(),
            ["Tag"] = "abc-123_XYZ!"
        });

        Assert.True(bag.Has("page"));
        Assert.Equal(3, bag.GetInt("PAGE"));
        Assert.True(bag.GetBoolean("active"));
        Assert.False(bag.GetBoolean("disabled"));
        Assert.Equal(guid, bag.Get<Guid>("id"));
        Assert.Equal("abcXYZ", bag.GetAlpha("tag"));
        Assert.Equal("abc123XYZ", bag.GetAlnum("tag"));
        Assert.Equal("123", bag.GetDigits("tag"));
        Assert.Equal(99, bag.Get("missing", 99));

        bag.Remove("page");
        Assert.False(bag.Has("page"));
    }

    [Fact]
    public void InputBag_And_ServerBag_BehaveLikeSymfonyBags()
    {
        var input = new InputBag(new Dictionary<string, object?>
        {
            ["name"] = "Alice",
            ["roles"] = new[] { "admin", "editor" }
        });

        Assert.Equal("Alice", input.GetScalar("name"));
        Assert.Throws<BadRequestHttpFoundationException>(() => input.GetScalar("roles"));

        var server = new ServerBag(new Dictionary<string, object?>
        {
            ["HTTP_ACCEPT_LANGUAGE"] = "en-US",
            ["CONTENT_TYPE"] = MediaTypes.ApplicationJsonUtf8,
            ["REMOTE_ADDR"] = "127.0.0.1"
        });

        var extracted = server.GetHeaders();
        Assert.Equal("en-US", extracted["ACCEPT-LANGUAGE"]);
        Assert.Equal(MediaTypes.ApplicationJsonUtf8, extracted["CONTENT-TYPE"]);
        Assert.False(extracted.ContainsKey("REMOTE-ADDR"));
    }

    [Fact]
    public void HeaderBag_SupportsMultiValueHeaders_And_DateParsing()
    {
        var headers = new HeaderBag();
        headers.AddHeader(HttpHeaders.SetCookie, "a=1; Path=/");
        headers.AddHeader(HttpHeaders.SetCookie, "b=2; Path=/");
        headers.Set(HttpHeaders.LastModified, "Wed, 21 Oct 2015 07:28:00 GMT");

        var cookies = headers.GetAll(HttpHeaders.SetCookie);
        Assert.Equal(2, cookies.Count);
        Assert.Equal("a=1; Path=/", cookies[0]);
        Assert.Equal("b=2; Path=/", cookies[1]);

        var date = headers.GetDate(HttpHeaders.LastModified);
        Assert.NotNull(date);
        Assert.Equal(2015, date.Value.Year);
    }

    [Fact]
    public void HeaderUtils_And_IpUtils_HandleParsingCidrAndAnonymization()
    {
        var parsed = HeaderUtils.ParseParameters("form-data; name=\"field;1\"; filename=\"a\\\"b.txt\"");
        Assert.Equal("field;1", parsed["name"]);
        Assert.Equal("a\"b.txt", parsed["filename"]);

        Assert.True(IpUtils.CheckIp("192.168.1.42", "192.168.1.0/24"));
        Assert.False(IpUtils.CheckIp("10.0.0.1", "192.168.1.0/24"));
        Assert.True(IpUtils.CheckIp("2001:db8::1", "2001:db8::/32"));

        Assert.Equal("192.168.1.0", IpUtils.Anonymize("192.168.1.42"));
        Assert.Equal("2001:db8:85a3::", IpUtils.Anonymize("2001:db8:85a3::8a2e:370:7334"));
    }

    [Fact]
    public async Task RequestStack_TracksNestedSubRequestsAcrossAsyncBoundaries()
    {
        var stack = new RequestStack();
        var main = Request.Create("/home");
        var sub = Request.Create("/_fragment/nav");

        Assert.Null(stack.CurrentRequest);
        stack.Push(main);
        Assert.Same(main, stack.CurrentRequest);
        Assert.Same(main, stack.MainRequest);
        Assert.Null(stack.ParentRequest);

        await Task.Yield();
        stack.Push(sub);
        Assert.Same(sub, stack.CurrentRequest);
        Assert.Same(main, stack.MainRequest);
        Assert.Same(main, stack.ParentRequest);
        Assert.Equal(2, stack.Count);

        Assert.Same(sub, stack.Pop());
        Assert.Same(main, stack.CurrentRequest);
        Assert.Same(main, stack.Pop());
        Assert.Null(stack.CurrentRequest);
    }

    [Fact]
    public void Request_SupportsMethodsNegotiationWithSpecificityTieBreak_And_TrustedProxies()
    {
        var post = Request.Create(
            "/api/items",
            HttpMethods.Post,
            query: new Dictionary<string, object?> { ["limit"] = 10 },
            headers: new Dictionary<string, object?>
            {
                [HttpHeaders.ContentType] = MediaTypes.ApplicationJsonUtf8,
                [HttpHeaders.XRequestedWith] = HttpHeaders.XmlHttpRequestValue,
                [HttpHeaders.Accept] = "text/*;q=0.8, application/json;q=0.8, */*;q=0.1"
            },
            content: "{\"name\":\"test\"}");

        Assert.True(post.IsMethod("post"));
        Assert.False(post.IsMethodSafe());
        Assert.False(post.IsMethodIdempotent());
        Assert.Equal(MediaTypes.ApplicationJsonUtf8, post.GetContentType());
        Assert.True(post.IsXmlHttpRequest());
        Assert.Equal(10, post.Query.GetInt("limit"));

        // Specificity tie-break: application/json (specificity 3) beats text/* (specificity 2) at equal q=0.8
        Assert.Equal("application/json", post.GetPreferredFormat(["text/plain", "application/json"]));
        Assert.True(post.PrefersJson());
        Assert.True(post.Accepts("image/png"));

        var proxied = new Request { ClientIp = "10.0.1.15" };
        Assert.True(proxied.IsFromTrustedProxy(["10.0.0.0/8"]));
        Assert.False(proxied.IsFromTrustedProxy(["192.168.0.0/16"]));
    }

    [Fact]
    public void Response_Prepare_HandlesHeadAndEmptyStatuses()
    {
        var ok = new Response("hello", headers: new Dictionary<string, object?> { [HttpHeaders.ContentType] = "text/html" });
        ok.Prepare(Request.Create("/", HttpMethods.Head));
        Assert.Equal(string.Empty, ok.Content);
        Assert.Equal("text/html; charset=utf-8", ok.Headers.Get<string>(HttpHeaders.ContentType));

        var noContent = new Response("ignored", HttpStatusCodes.NoContent);
        noContent.Prepare(Request.Create("/"));
        Assert.True(noContent.IsEmpty);
        Assert.Equal(string.Empty, noContent.Content);
        Assert.False(noContent.Headers.Has(HttpHeaders.ContentType));
    }

    [Fact]
    public void Cookie_SerializesParsesAndSupportsMultipleCookiesOnResponse()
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
        response.SetCookie(Cookie.Create("prefs", "dark"));
        Assert.Equal(2, response.Cookies.Count);
        Assert.Equal(2, response.Headers.GetAll(HttpHeaders.SetCookie).Count);

        response.RemoveCookie("session_id", "/admin", "example.com");
        Assert.Equal(2, response.Cookies.Count);
        Assert.Equal(TimeSpan.Zero, response.Cookies.First(c => c.Name == "session_id").MaxAge);
    }

    [Fact]
    public void JsonResponse_And_RedirectResponse_ValidateAndFormatCorrectly()
    {
        var json = new JsonResponse(new { FirstName = "Ada", IsAdmin = true }, HttpStatusCodes.Created);
        Assert.Equal(HttpStatusCodes.Created, json.StatusCode);
        Assert.Equal(MediaTypes.ApplicationJsonUtf8, json.Headers.Get<string>(HttpHeaders.ContentType));
        Assert.Equal("{\"firstName\":\"Ada\",\"isAdmin\":true}", json.Content);

        var redirect = new RedirectResponse("/dashboard");
        Assert.Equal(HttpStatusCodes.Found, redirect.StatusCode);
        Assert.True(redirect.IsRedirection);
        Assert.Equal("/dashboard", redirect.Headers.Get<string>(HttpHeaders.Location));

        var ex = Assert.Throws<InvalidRedirectException>(() => new RedirectResponse("  "));
        Assert.IsAssignableFrom<IHttpFoundationException>(ex);
        Assert.Throws<InvalidRedirectException>(() => new RedirectResponse("/ok", HttpStatusCodes.Ok));
    }

    [Fact]
    public async Task BinaryFileResponse_And_StreamedResponse_StreamSafely()
    {
        var tempFile = Path.Combine(_tempDir, "export.json");
        await File.WriteAllTextAsync(tempFile, "{\"hello\":\"world\"}");

        var fileResponse = new BinaryFileResponse(tempFile, contentDisposition: ContentDisposition.Attachment, fileName: "export.json");
        Assert.Equal("application/json; charset=utf-8", fileResponse.Headers.Get<string>(HttpHeaders.ContentType));
        Assert.Contains("attachment; filename=\"export.json\"", fileResponse.Headers.Get<string>(HttpHeaders.ContentDisposition));
        Assert.True(fileResponse.Headers.Has(HttpHeaders.ETag));
        Assert.True(fileResponse.Headers.Has(HttpHeaders.LastModified));

        using var ms = new MemoryStream();
        await fileResponse.WriteToAsync(ms);
        Assert.Equal("{\"hello\":\"world\"}", Encoding.UTF8.GetString(ms.ToArray()));
        Assert.Throws<FileNotFoundHttpFoundationException>(() => new BinaryFileResponse(Path.Combine(_tempDir, "missing.txt")));

        var callCount = 0;
        var streamed = new StreamedResponse(async (stream, ct) =>
        {
            callCount++;
            await stream.WriteAsync(Encoding.UTF8.GetBytes("chunk-1|chunk-2"), ct);
        });

        using var output = new MemoryStream();
        await Task.WhenAll(streamed.SendContentAsync(output), streamed.SendContentAsync(output));

        Assert.Equal(1, callCount);
        Assert.True(streamed.IsSent);
        Assert.Equal("chunk-1|chunk-2", Encoding.UTF8.GetString(output.ToArray()));
    }

    [Fact]
    public async Task UploadedFile_MoveAsync_SavesSafelyAndPreventsPathTraversal()
    {
        var payload = Encoding.UTF8.GetBytes("hello file");
        var upload = new UploadedFile(
            "notes.txt",
            MediaTypes.TextPlainUtf8,
            payload.Length,
            () => new MemoryStream(payload));

        var savedPath = await upload.MoveAsync(_tempDir, "../../escaped.txt");
        Assert.Equal(Path.Combine(_tempDir, "escaped.txt"), savedPath);
        Assert.True(File.Exists(savedPath));
        Assert.Equal("hello file", await File.ReadAllTextAsync(savedPath));
    }

    [Fact]
    public void SessionStorage_And_InMemorySession_SupportLifecycleFlashesAndMigration()
    {
        var storage = new SessionStorage();
        var session = storage.GetOrCreate(null);
        Assert.True(session.IsStarted);

        session.Set("user_id", 42);
        session.AddFlash("success", "Saved!");

        var fetched = storage.GetOrCreate(session.Id);
        Assert.Same(session, fetched);
        Assert.Equal(42, fetched.Get<int>("user_id"));

        var oldId = session.Id;
        Assert.True(storage.Migrate(session, destroy: false));
        Assert.NotEqual(oldId, session.Id);
        Assert.False(storage.TryGet(oldId, out _));
        Assert.True(storage.TryGet(session.Id, out _));
        Assert.Equal(42, session.Get<int>("user_id"));

        var flashes = session.ConsumeFlashes();
        Assert.Equal(["Saved!"], flashes["success"]);
        Assert.Empty(session.ConsumeFlashes());

        session.Clear();
        Assert.False(session.Has("user_id"));
        Assert.True(storage.Remove(session.Id));
        Assert.Equal(0, storage.Count);
    }
}
