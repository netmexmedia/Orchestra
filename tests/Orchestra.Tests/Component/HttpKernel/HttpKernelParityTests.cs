using Orchestra.Component.DependencyInjection;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel;
using Orchestra.Component.HttpKernel.Attribute;
using Orchestra.Component.HttpKernel.Controller.ArgumentResolver;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.HttpKernel.EventListener;
using Orchestra.Component.Routing.Loader;
using Orchestra.Contracts.HttpKernel;
using RequestStack = Orchestra.Component.HttpKernel.RequestStack;
using Xunit;

namespace Orchestra.Tests.Component.HttpKernel;

public class HttpKernelParityTests
{
    public sealed class SampleController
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
                typeof(SampleController),
                typeof(SampleController).GetMethod(nameof(Sub))!));
            subReq.Attributes.Set("item", "widget");

            var subRes = await kernel.HandleAsync(subReq, HttpRequestType.SubRequest);
            return new Response($"main({subRes.Content})");
        }

        public Response Search([MapQueryParameter("q")] string query, [MapQueryParameter] int page = 1)
            => new($"{query}:{page}");
    }

    [Fact]
    public async Task SubRequests_TrackRequestStack_AndDispatchIsMainRequestFlag()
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
        container.Register<SampleController>();
        container.Compile();

        var mainReq = Request.Create("/home");
        mainReq.Attributes.Set(HttpKernelAttributes.Controller, new ControllerReference(
            typeof(SampleController),
            typeof(SampleController).GetMethod(nameof(SampleController.Main))!));

        var response = await kernel.HandleAsync(mainReq);

        Assert.Equal("main(sub:widget)", response.Content);
        Assert.Null(stack.CurrentRequest);
        Assert.Equal(2, observedTypes.Count);
        Assert.Equal(("/home", HttpRequestType.MainRequest, true), observedTypes[0]);
        Assert.Equal(("/_fragment", HttpRequestType.SubRequest, false), observedTypes[1]);
    }

    [Fact]
    public async Task CorsListener_HandlesPreflightAndActualRequests()
    {
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        dispatcher.AddSubscriber(new CorsListener(new CorsOptions
        {
            AllowedOrigins = ["https://example.com"],
            AllowCredentials = true,
            ExposedHeaders = ["X-Total-Count"]
        }));

        var container = new ContainerBuilder();
        container.Register<SampleController>();
        container.Compile();

        var kernel = new Orchestra.Component.HttpKernel.HttpKernel(dispatcher, container, new ArgumentResolver([new QueryParameterValueResolver()]));

        // 1. Preflight OPTIONS
        var preflight = Request.Create(
            "/api/items",
            HttpMethods.Options,
            headers: new Dictionary<string, object?>
            {
                [HttpHeaders.Origin] = "https://example.com",
                [HttpHeaders.AccessControlRequestMethod] = "POST",
                [HttpHeaders.AccessControlRequestHeaders] = "Content-Type"
            });

        var preflightRes = await kernel.HandleAsync(preflight);
        Assert.Equal(HttpStatusCodes.NoContent, preflightRes.StatusCode);
        Assert.Equal("https://example.com", preflightRes.Headers.Get<string>(HttpHeaders.AccessControlAllowOrigin));
        Assert.Equal("true", preflightRes.Headers.Get<string>(HttpHeaders.AccessControlAllowCredentials));

        // 2. Actual GET with [MapQueryParameter]
        var actual = Request.Create(
            "/api/items",
            HttpMethods.Get,
            query: new Dictionary<string, object?> { ["q"] = "books", ["page"] = "3" },
            headers: new Dictionary<string, object?> { [HttpHeaders.Origin] = "https://example.com" });
        actual.Attributes.Set(HttpKernelAttributes.Controller, new ControllerReference(
            typeof(SampleController),
            typeof(SampleController).GetMethod(nameof(SampleController.Search))!));

        var actualRes = await kernel.HandleAsync(actual);
        Assert.Equal("books:3", actualRes.Content);
        Assert.Equal("https://example.com", actualRes.Headers.Get<string>(HttpHeaders.AccessControlAllowOrigin));
        Assert.Equal("X-Total-Count", actualRes.Headers.Get<string>(HttpHeaders.AccessControlExposeHeaders));
    }
}
