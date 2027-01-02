using Orchestra.Component.DependencyInjection;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpFoundation.Session;
using Orchestra.Component.HttpKernel;
using Orchestra.Component.HttpKernel.Attribute;
using Orchestra.Component.HttpKernel.Controller.ArgumentResolver;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.HttpKernel.EventListener;
using Orchestra.Component.HttpKernel.Exception;
using Orchestra.Component.Routing.Loader;
using Orchestra.Component.Routing.Matcher;
using Orchestra.Contracts.HttpKernel;
using Orchestra.Contracts.Routing.Attribute;
using Orchestra.Contracts.Validator;
using Xunit;

namespace Orchestra.Tests.Component.HttpKernel;

public class HttpKernelTests
{
    public record ItemDto(string Name);

    public enum SortDirection
    {
        Asc,
        Desc
    }

    [Route("/items")]
    public sealed class ItemController
    {
        [Route("/{id<\\d+>}", name: "item_get", methods: ["GET"])]
        [Cache(maxAge: 60, isPublic: true, etag: true)]
        public ItemDto Get(int id, Request request)
        {
            request.Session?.Set("last_item", id);
            return new ItemDto($"Item-{id}");
        }

        [Route("/", name: "item_create", methods: ["POST"])]
        [StatusCode(HttpStatusCodes.Created)]
        public ItemDto Create([MapRequestPayload] ItemDto payload) => payload;

        [Route("/limited", name: "item_limited", methods: ["GET"])]
        [RateLimit(limit: 1, windowSeconds: 60)]
        public Response Limited() => new("ok");

        [Route("/void-task", name: "item_void_task", methods: ["POST"])]
        public async Task VoidTaskAsync(CancellationToken cancellationToken)
        {
            await Task.Yield();
            Assert.False(cancellationToken.IsCancellationRequested);
        }

        [Route("/value-task", name: "item_value_task", methods: ["GET"])]
        public async ValueTask<ItemDto> ValueTaskAsync()
        {
            await Task.Yield();
            return new ItemDto("FromValueTask");
        }

        [Route("/search", name: "item_search", methods: ["GET"])]
        public Response Search(
            [MapQueryParameter("q")] string query,
            [MapQueryParameter] Guid? filterId,
            [MapQueryParameter] SortDirection sort = SortDirection.Asc,
            [MapQueryParameter] int page = 1)
            => new($"{query}:{filterId}:{sort}:{page}");

        [Route("/upload", name: "item_upload", methods: ["POST"])]
        public Response Upload(UploadedFile? avatar)
            => new(avatar is null ? "no-file" : avatar.ClientOriginalName);

        [Route("/stream", name: "item_stream", methods: ["GET"])]
        public StreamedResponse Stream()
            => new(async (stream, ct) =>
            {
                await stream.WriteAsync("chunked"u8.ToArray(), ct);
            });
    }

    public sealed class SubRequestController
    {
        public Response Sub(Request request)
            => new($"sub:{request.Attributes.Get<string>("item")}");

        public async Task<Response> Main(Request request, IHttpKernel kernel, RequestStack stack)
        {
            Assert.Same(request, stack.MainRequest);
            Assert.Same(request, stack.CurrentRequest);
            Assert.Null(stack.ParentRequest);

            var subReq = Request.Create("/_fragment");
            subReq.Attributes.Set(HttpKernelAttributes.Controller, new ControllerReference(
                typeof(SubRequestController),
                typeof(SubRequestController).GetMethod(nameof(Sub))!));
            subReq.Attributes.Set("item", "widget");

            var subRes = await kernel.HandleAsync(subReq, HttpRequestType.SubRequest);
            return new Response($"main({subRes.Content})");
        }
    }

    private sealed class NoOpValidator : IValidator
    {
        public IReadOnlyList<ConstraintViolation> Validate(object target) => [];
    }

    private static (Orchestra.Component.HttpKernel.HttpKernel Kernel, SessionStorage Sessions, Orchestra.Component.EventDispatcher.EventDispatcher Dispatcher) CreateKernel()
    {
        var container = new ContainerBuilder();
        container.Register<ItemController>();
        container.Compile();

        var routes = AttributeRouteLoader.LoadFromTypes([typeof(ItemController)]);
        var sessions = new SessionStorage();

        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        dispatcher.AddSubscriber(new SessionListener(sessions));
        dispatcher.AddSubscriber(new RouterListener(new UrlMatcher(routes)));
        dispatcher.AddSubscriber(new RateLimitListener());
        dispatcher.AddSubscriber(new JsonViewListener());
        dispatcher.AddSubscriber(new CacheListener());
        dispatcher.AddSubscriber(new ResponseListener());
        dispatcher.AddSubscriber(new StreamedResponseListener());
        dispatcher.AddSubscriber(new ExceptionListener(debug: true));

        var resolver = new ArgumentResolver([
            new RequestValueResolver(),
            new QueryParameterValueResolver(),
            new RequestPayloadValueResolver(new NoOpValidator()),
            new UploadedFileValueResolver(),
            new RequestAttributeValueResolver(),
            new ServiceValueResolver(container)
        ]);

        return (new Orchestra.Component.HttpKernel.HttpKernel(dispatcher, container, resolver), sessions, dispatcher);
    }

    [Fact]
    public async Task HandleAsync_DispatchesRoute_SerializesDto_SetsCacheAndSession()
    {
        var (kernel, _, _) = CreateKernel();
        var request = Request.Create("/items/7", HttpMethods.Get);

        var response = await kernel.HandleAsync(request);

        Assert.Equal(HttpStatusCodes.Ok, response.StatusCode);
        Assert.Equal("{\"name\":\"Item-7\"}", response.Content);
        Assert.Equal("public, max-age=60", response.Headers.Get<string>(HttpHeaders.CacheControl));
        Assert.NotNull(response.Headers.Get<string>(HttpKernelHeaders.ETag));
        Assert.Contains(SessionListener.CookieName, response.Headers.Get<string>(HttpHeaders.SetCookie));
    }

    [Fact]
    public async Task HandleAsync_UnwrapsNonGenericTaskAsNoContent_AndValueTaskOfTAsDto()
    {
        var (kernel, _, _) = CreateKernel();

        var voidRes = await kernel.HandleAsync(Request.Create("/items/void-task", HttpMethods.Post));
        Assert.Equal(HttpStatusCodes.NoContent, voidRes.StatusCode);
        Assert.Equal(string.Empty, voidRes.Content);

        var vtRes = await kernel.HandleAsync(Request.Create("/items/value-task", HttpMethods.Get));
        Assert.Equal(HttpStatusCodes.Ok, vtRes.StatusCode);
        Assert.Equal("{\"name\":\"FromValueTask\"}", vtRes.Content);
    }

    [Fact]
    public async Task ControllerArgumentsEvent_AllowsModifyingResolvedArguments()
    {
        var (kernel, _, dispatcher) = CreateKernel();
        dispatcher.AddListener<ControllerArgumentsEvent>(e =>
        {
            if (e.ControllerMethod.Name == nameof(ItemController.Get))
                e.Arguments[0] = 42;
        });

        var response = await kernel.HandleAsync(Request.Create("/items/7", HttpMethods.Get));
        Assert.Equal("{\"name\":\"Item-42\"}", response.Content);
    }

    [Fact]
    public async Task CacheListener_Returns304_ForWeakAndMultiValueIfNoneMatch()
    {
        var (kernel, _, _) = CreateKernel();
        var first = await kernel.HandleAsync(Request.Create("/items/7", HttpMethods.Get));
        var etag = first.Headers.Get<string>(HttpKernelHeaders.ETag)!;

        var conditional = Request.Create(
            "/items/7",
            HttpMethods.Get,
            headers: new Dictionary<string, object?>
            {
                [HttpKernelHeaders.IfNoneMatch] = $"\"other-tag\", W/{etag}"
            });

        var second = await kernel.HandleAsync(conditional);

        Assert.Equal(HttpStatusCodes.NotModified, second.StatusCode);
        Assert.Equal(string.Empty, second.Content);
    }

    [Fact]
    public async Task QueryParameterAndNullableFileResolvers_ConvertRichTypes_AndHandleInvalidValues()
    {
        var (kernel, _, _) = CreateKernel();
        var id = Guid.NewGuid();

        var valid = Request.Create(
            "/items/search",
            HttpMethods.Get,
            query: new Dictionary<string, object?>
            {
                ["q"] = "books",
                ["filterId"] = id.ToString(),
                ["sort"] = "desc",
                ["page"] = "3"
            });

        var validRes = await kernel.HandleAsync(valid);
        Assert.Equal($"books:{id}:Desc:3", validRes.Content);

        var invalid = Request.Create(
            "/items/search",
            HttpMethods.Get,
            query: new Dictionary<string, object?>
            {
                ["q"] = "books",
                ["page"] = "not-a-number"
            });

        var invalidRes = await kernel.HandleAsync(invalid);
        Assert.Equal(HttpStatusCodes.BadRequest, invalidRes.StatusCode);

        var uploadRes = await kernel.HandleAsync(Request.Create("/items/upload", HttpMethods.Post));
        Assert.Equal("no-file", uploadRes.Content);
    }

    [Fact]
    public async Task MapRequestPayload_DeserializesBody_And_HonorsStatusCodeAttribute()
    {
        var (kernel, _, _) = CreateKernel();
        var request = Request.Create(
            "/items",
            HttpMethods.Post,
            content: "{\"name\":\"Widget\"}");

        var response = await kernel.HandleAsync(request);

        Assert.Equal(HttpStatusCodes.Created, response.StatusCode);
        Assert.Equal("{\"name\":\"Widget\"}", response.Content);
    }

    [Fact]
    public async Task RateLimitListener_Returns429_WhenLimitExceeded()
    {
        var (kernel, _, _) = CreateKernel();

        var first = await kernel.HandleAsync(Request.Create("/items/limited", HttpMethods.Get));
        Assert.Equal(HttpStatusCodes.Ok, first.StatusCode);

        var second = await kernel.HandleAsync(Request.Create("/items/limited", HttpMethods.Get));
        Assert.Equal(HttpStatusCodes.TooManyRequests, second.StatusCode);
        Assert.True(second.Headers.Has(HttpKernelHeaders.RetryAfter));
    }

    [Fact]
    public async Task SubRequests_TrackUnifiedRequestStack_AndDispatchIsMainRequestFlag()
    {
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        var observedTypes = new List<(string Path, HttpRequestType Type, bool IsMain)>();

        dispatcher.AddListener<RequestEvent>(e =>
            observedTypes.Add((e.Request.PathInfo, e.RequestType, e.IsMainRequest)));

        var container = new ContainerBuilder();
        var stack = new RequestStack();
        var resolvers = new IArgumentValueResolver[]
        {
            new RequestValueResolver(),
            new ServiceValueResolver(container)
        };
        var kernel = new Orchestra.Component.HttpKernel.HttpKernel(dispatcher, container, new ArgumentResolver(resolvers), stack);

        container.RegisterInstance<IHttpKernel>(kernel);
        container.RegisterInstance(stack);
        container.Register<SubRequestController>();
        container.Compile();

        var mainReq = Request.Create("/home");
        mainReq.Attributes.Set(HttpKernelAttributes.Controller, new ControllerReference(
            typeof(SubRequestController),
            typeof(SubRequestController).GetMethod(nameof(SubRequestController.Main))!));

        var response = await kernel.HandleAsync(mainReq);

        Assert.Equal("main(sub:widget)", response.Content);
        Assert.Null(stack.CurrentRequest);
        Assert.Equal(2, observedTypes.Count);
        Assert.Equal(("/home", HttpRequestType.MainRequest, true), observedTypes[0]);
        Assert.Equal(("/_fragment", HttpRequestType.SubRequest, false), observedTypes[1]);
    }

    [Fact]
    public async Task CorsListener_HandlesPreflight_AndPreservesExistingVaryHeader()
    {
        const string origin = "https://" + "app.orchestra.local";
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        dispatcher.AddListener<ResponseEvent>(e => e.Response.Headers.Set(HttpHeaders.Vary, "Accept-Encoding"), priority: 10);
        dispatcher.AddSubscriber(new CorsListener(new CorsOptions
        {
            AllowedOrigins = ["https://*.orchestra.local"],
            AllowCredentials = true,
            ExposedHeaders = ["X-Total-Count"]
        }));

        var container = new ContainerBuilder();
        var kernel = new Orchestra.Component.HttpKernel.HttpKernel(dispatcher, container, new ArgumentResolver([]));

        var preflight = Request.Create(
            "/api/items",
            HttpMethods.Options,
            headers: new Dictionary<string, object?>
            {
                [HttpHeaders.Origin] = origin,
                [HttpHeaders.AccessControlRequestMethod] = "POST",
                [HttpHeaders.AccessControlRequestHeaders] = "Content-Type"
            });

        var preflightRes = await kernel.HandleAsync(preflight);
        Assert.Equal(HttpStatusCodes.NoContent, preflightRes.StatusCode);
        Assert.Equal(origin, preflightRes.Headers.Get<string>(HttpHeaders.AccessControlAllowOrigin));
        Assert.Equal("true", preflightRes.Headers.Get<string>(HttpHeaders.AccessControlAllowCredentials));
        Assert.Contains("Accept-Encoding", preflightRes.Headers.Get<string>(HttpHeaders.Vary));
        Assert.Contains("Origin", preflightRes.Headers.Get<string>(HttpHeaders.Vary));
    }

    [Fact]
    public async Task StreamedResponseListener_And_TerminateAsync_ExecuteLifecycleHooks()
    {
        var (kernel, _, dispatcher) = CreateKernel();
        var terminated = false;
        dispatcher.AddListener<TerminateEvent>(_ => terminated = true);

        var request = Request.Create("/items/stream", HttpMethods.Get);
        var response = await kernel.HandleAsync(request);
        await kernel.TerminateAsync(request, response);

        Assert.True(terminated);
        var streamed = Assert.IsType<StreamedResponse>(response);
        Assert.False(streamed.IsSent);

        using var buffer = new MemoryStream();
        await streamed.SendContentAsync(buffer);
        Assert.True(streamed.IsSent);
        Assert.Equal("chunked", System.Text.Encoding.UTF8.GetString(buffer.ToArray()));
    }

    [Fact]
    public async Task ExceptionListener_ConvertsUnknownRouteTo404JsonResponse()
    {
        var (kernel, _, _) = CreateKernel();
        var response = await kernel.HandleAsync(Request.Create("/unknown", HttpMethods.Get));

        Assert.Equal(HttpStatusCodes.NotFound, response.StatusCode);
        Assert.Equal(MediaTypes.ApplicationJsonUtf8, response.Headers.Get<string>(HttpHeaders.ContentType));
    }
    
        [Fact]
    public async Task RouterListener_And_PayloadResolver_Map405And415HttpExceptions()
    {
        var (kernel, _, _) = CreateKernel();

        // 405 Method Not Allowed on GET-only route
        var wrongMethod = await kernel.HandleAsync(Request.Create("/items/limited", HttpMethods.Delete));
        Assert.Equal(HttpStatusCodes.MethodNotAllowed, wrongMethod.StatusCode);
        Assert.Contains("GET", wrongMethod.Headers.Get<string>(HttpKernelHeaders.Allow));

        // 415 Unsupported Media Type on [MapRequestPayload]
        var wrongMedia = Request.Create(
            "/items",
            HttpMethods.Post,
            content: "<item />",
            headers: new Dictionary<string, object?> { [HttpHeaders.ContentType] = "application/xml" });

        var unsupportedRes = await kernel.HandleAsync(wrongMedia);
        Assert.Equal(HttpStatusCodes.UnsupportedMediaType, unsupportedRes.StatusCode);
    }

    [Fact]
    public async Task ExceptionListener_MapsStandardHttpExceptions_AndRespectsDebugFlag()
    {
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        dispatcher.AddSubscriber(new ExceptionListener(debug: false));

        var container = new ContainerBuilder();
        var kernel = new Orchestra.Component.HttpKernel.HttpKernel(dispatcher, container, new ArgumentResolver([]));

        var req = Request.Create("/secret");
        dispatcher.AddListener<RequestEvent>(_ => throw new UnauthorizedHttpException("Bearer realm=\"api\"", "Token required"));

        var res = await kernel.HandleAsync(req);

        Assert.Equal(HttpStatusCodes.Unauthorized, res.StatusCode);
        Assert.Equal("Bearer realm=\"api\"", res.Headers.Get<string>(HttpHeaders.WwwAuthenticate));
        Assert.DoesNotContain("Token required", res.Content);
    }

    [Fact]
    public async Task CatchExceptionsFalse_RethrowsOriginalExceptionWithStackTrace()
    {
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        var container = new ContainerBuilder();
        var kernel = new Orchestra.Component.HttpKernel.HttpKernel(dispatcher, container, new ArgumentResolver([]));

        var req = Request.Create("/boom");
        dispatcher.AddListener<RequestEvent>(_ => throw new ConflictHttpException("Duplicate entry"));

        var ex = await Assert.ThrowsAsync<ConflictHttpException>(
            () => kernel.HandleAsync(req, HttpRequestType.MainRequest, catchExceptions: false));

        Assert.Equal(HttpStatusCodes.Conflict, ex.StatusCode);
        Assert.Equal("Duplicate entry", ex.Message);
    }
}
