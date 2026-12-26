using Orchestra.Component.DependencyInjection;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpFoundation.Session;
using Orchestra.Component.HttpKernel;
using Orchestra.Component.HttpKernel.Attribute;
using Orchestra.Component.HttpKernel.Controller.ArgumentResolver;
using Orchestra.Component.HttpKernel.EventListener;
using Orchestra.Component.HttpKernel.Exception;
using Orchestra.Component.Routing;
using Orchestra.Component.Routing.Attribute;
using Orchestra.Component.Routing.Loader;
using Orchestra.Component.Routing.Matcher;
using Orchestra.Contracts.Validator;
using Xunit;

namespace Orchestra.Tests.Component.HttpKernel;

public class HttpKernelTests
{
    public record ItemDto(string Name);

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
    }

    private sealed class NoOpValidator : IValidator
    {
        public IReadOnlyList<ConstraintViolation> Validate(object target) => [];
    }

    private static (Orchestra.Component.HttpKernel.HttpKernel Kernel, SessionStorage Sessions) CreateKernel()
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
        dispatcher.AddSubscriber(new ExceptionListener(debug: true));

        var resolver = new ArgumentResolver([
            new RequestValueResolver(),
            new RequestPayloadValueResolver(new NoOpValidator()),
            new UploadedFileValueResolver(),
            new RequestAttributeValueResolver(),
            new ServiceValueResolver(container)
        ]);

        return (new Orchestra.Component.HttpKernel.HttpKernel(dispatcher, container, resolver), sessions);
    }

    [Fact]
    public async Task HandleAsync_DispatchesRoute_SerializesDto_SetsCacheAndSession()
    {
        var (kernel, _) = CreateKernel();
        var request = Request.Create("/items/7", HttpMethods.Get);

        var response = await kernel.HandleAsync(request);

        Assert.Equal(HttpStatusCodes.Ok, response.StatusCode);
        Assert.Equal("{\"name\":\"Item-7\"}", response.Content);
        Assert.Equal("public, max-age=60", response.Headers.Get<string>(HttpHeaders.CacheControl));
        Assert.NotNull(response.Headers.Get<string>(HttpKernelHeaders.ETag));
        Assert.Contains(SessionListener.CookieName, response.Headers.Get<string>(HttpHeaders.SetCookie));
    }

    [Fact]
    public async Task CacheListener_Returns304NotModified_WhenIfNoneMatchMatchesETag()
    {
        var (kernel, _) = CreateKernel();
        var first = await kernel.HandleAsync(Request.Create("/items/7", HttpMethods.Get));
        var etag = first.Headers.Get<string>(HttpKernelHeaders.ETag)!;

        var conditional = Request.Create(
            "/items/7",
            HttpMethods.Get,
            headers: new Dictionary<string, object?> { [HttpKernelHeaders.IfNoneMatch] = etag });

        var second = await kernel.HandleAsync(conditional);

        Assert.Equal(304, second.StatusCode);
        Assert.Equal(string.Empty, second.Content);
    }

    [Fact]
    public async Task MapRequestPayload_DeserializesBody_And_HonorsStatusCodeAttribute()
    {
        var (kernel, _) = CreateKernel();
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
        var (kernel, _) = CreateKernel();

        var first = await kernel.HandleAsync(Request.Create("/items/limited", HttpMethods.Get));
        Assert.Equal(HttpStatusCodes.Ok, first.StatusCode);

        var second = await kernel.HandleAsync(Request.Create("/items/limited", HttpMethods.Get));
        Assert.Equal(429, second.StatusCode);
        Assert.True(second.Headers.Has(HttpKernelHeaders.RetryAfter));
    }

    [Fact]
    public async Task ExceptionListener_ConvertsUnknownRouteTo404JsonResponse()
    {
        var (kernel, _) = CreateKernel();
        var response = await kernel.HandleAsync(Request.Create("/unknown", HttpMethods.Get));

        Assert.Equal(HttpStatusCodes.NotFound, response.StatusCode);
        Assert.Equal(MediaTypes.ApplicationJsonUtf8, response.Headers.Get<string>(HttpHeaders.ContentType));
    }
}
