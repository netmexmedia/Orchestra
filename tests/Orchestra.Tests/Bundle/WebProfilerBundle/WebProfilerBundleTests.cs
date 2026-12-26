using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Routing.Attribute;
using Orchestra.Contracts.Service;
using Orchestra.Tests.Fixtures;

namespace Orchestra.Tests.Bundle.WebProfilerBundle;

public sealed class WebProfilerBundleTests
{
    [AsController]
    [Route("/profiler-demo")]
    public sealed class ProfilerDemoController
    {
        [Route("/page", "profiler_demo_page", ["GET"])]
        public Response Page()
            => new("<html><body><h1>Hello</h1></body></html>", 200, new Dictionary<string, object?>
            {
                ["Content-Type"] = "text/html; charset=utf-8"
            });
    }

    [Fact]
    public async Task WebProfilerBundle_CapturesProfile_InjectsToolbar_And_ServesProfilerEndpoint()
    {
        var kernel = new OrchestraKernel()
            .AddBundle<Orchestra.Bundle.WebProfilerBundle.WebProfilerBundle>()
            .ConfigureServices(c => c.Register<ProfilerDemoController>());

        var browser = new KernelBrowser(kernel.Boot(debug: true));

        var pageRes = await browser.RequestAsync("GET", "/profiler-demo/page");
        Assert.Equal(200, pageRes.StatusCode);

        var token = pageRes.Headers.Get<string>("X-Debug-Token");
        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.Equal($"/_profiler/{token}", pageRes.Headers.Get<string>("X-Debug-Token-Link"));
        Assert.Contains("id=\"orchestra-wdt\"", pageRes.Content);

        var profileRes = await browser.RequestAsync("GET", $"/_profiler/{token}");
        Assert.Equal(200, profileRes.StatusCode);

        using var json = browser.GetJsonResponse();
        Assert.Equal(token, json.RootElement.GetProperty("token").GetString());
        Assert.Equal("profiler_demo_page", json.RootElement.GetProperty("matchedRoute").GetString());
        Assert.Equal(200, json.RootElement.GetProperty("statusCode").GetInt32());
    }
}
