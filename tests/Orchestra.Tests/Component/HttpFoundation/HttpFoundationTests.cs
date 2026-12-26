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
    public void ParameterBag_IsCaseInsensitive_And_ConvertsTypes()
    {
        var bag = new ParameterBag(new Dictionary<string, object?>
        {
            ["Page"] = "3",
            ["Active"] = true
        });

        Assert.True(bag.Has("page"));
        Assert.Equal(3, bag.Get<int>("PAGE"));
        Assert.True(bag.Get<bool>("active"));
        Assert.Equal(99, bag.Get("missing", 99));

        bag.Remove("page");
        Assert.False(bag.Has("page"));
    }

    [Fact]
    public void Request_SupportsMethodsHeadersAndFactoryCreate()
    {
        var request = Request.Create(
            "/api/items",
            HttpMethods.Post,
            query: new Dictionary<string, object?> { ["limit"] = 10 },
            headers: new Dictionary<string, object?>
            {
                [HttpHeaders.ContentType] = MediaTypes.ApplicationJsonUtf8,
                [HttpHeaders.XRequestedWith] = HttpHeaders.XmlHttpRequestValue
            },
            content: "{\"name\":\"test\"}");

        Assert.True(request.IsMethod("post"));
        Assert.False(request.IsMethod(HttpMethods.Get));
        Assert.Equal(MediaTypes.ApplicationJsonUtf8, request.GetContentType());
        Assert.True(request.IsXmlHttpRequest());
        Assert.Equal(10, request.Query.Get<int>("limit"));
    }

    [Fact]
    public void Response_SetsDefaultContentType_And_StatusFlags()
    {
        var ok = new Response("hello");
        Assert.Equal(HttpStatusCodes.Ok, ok.StatusCode);
        Assert.Equal(MediaTypes.TextPlainUtf8, ok.Headers.Get<string>(HttpHeaders.ContentType));
        Assert.True(ok.IsSuccessful);

        var notFound = new Response("missing", HttpStatusCodes.NotFound);
        Assert.True(notFound.IsClientError);
        Assert.False(notFound.IsSuccessful);
    }

    [Fact]
    public void JsonResponse_SerializesCamelCase_And_SetsJsonContentType()
    {
        var response = new JsonResponse(new { FirstName = "Ada", IsAdmin = true }, HttpStatusCodes.Created);

        Assert.Equal(HttpStatusCodes.Created, response.StatusCode);
        Assert.Equal(MediaTypes.ApplicationJsonUtf8, response.Headers.Get<string>(HttpHeaders.ContentType));
        Assert.Equal("{\"firstName\":\"Ada\",\"isAdmin\":true}", response.Content);
    }

    [Fact]
    public void RedirectResponse_SetsLocationHeader_And_RejectsEmptyUrl()
    {
        var redirect = new RedirectResponse("/dashboard");
        Assert.Equal(HttpStatusCodes.Found, redirect.StatusCode);
        Assert.True(redirect.IsRedirection);
        Assert.Equal("/dashboard", redirect.Headers.Get<string>(HttpHeaders.Location));

        var ex = Assert.Throws<InvalidRedirectException>(() => new RedirectResponse("  "));
        Assert.IsAssignableFrom<IHttpFoundationException>(ex);
    }

    [Fact]
    public async Task UploadedFile_MoveAsync_SavesStreamToDisk()
    {
        var payload = Encoding.UTF8.GetBytes("hello file");
        var upload = new UploadedFile(
            "notes.txt",
            MediaTypes.TextPlainUtf8,
            payload.Length,
            () => new MemoryStream(payload));

        Assert.Equal(".txt", upload.ClientOriginalExtension);

        var savedPath = await upload.MoveAsync(_tempDir, "saved.txt");

        Assert.True(File.Exists(savedPath));
        Assert.Equal("hello file", await File.ReadAllTextAsync(savedPath));
    }
    
    [Fact]
    public void InMemorySession_StoresValues_And_ConsumesFlashesOnce()
    {
        var session = new InMemorySession("sess-1");
        Assert.False(session.IsModified);

        session.Set("user_id", 42);
        session.AddFlash("success", "Saved!");

        Assert.True(session.IsModified);
        Assert.Equal(42, session.Get<int>("user_id"));

        var flashes = session.ConsumeFlashes();
        Assert.Equal(["Saved!"], flashes["success"]);
        Assert.Empty(session.ConsumeFlashes());

        session.Clear();
        Assert.False(session.Has("user_id"));
    }

    [Fact]
    public void SessionStorage_CreatesAndRetrievesExistingSessions()
    {
        var storage = new SessionStorage();
        var created = storage.GetOrCreate(null);
        created.Set("role", "admin");

        var fetched = storage.GetOrCreate(created.Id);
        Assert.Same(created, fetched);
        Assert.Equal("admin", fetched.Get<string>("role"));

        Assert.True(storage.Remove(created.Id));
        Assert.Equal(0, storage.Count);
    }
}
