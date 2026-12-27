using Orchestra.Bridge.EntityFrameworkCore.Profiling;
using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Bundle.FrameworkBundle.Controller;
using Orchestra.Bundle.WebProfilerBundle.Collector;
using Orchestra.Bundle.WebProfilerBundle.Profiler;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Routing.Attribute;
using Xunit;

namespace Orchestra.Tests.Bundle.WebProfilerBundle;

public class WebProfilerParityTests
{
    [Route("/profiler-demo")]
    public sealed class ProfilerDemoController(
        IDbQueryLogger queryLogger,
        MessengerCollector messengerCollector) : AbstractController
    {
        [Route("/page", name: "profiler_demo_page", methods: ["GET"])]
        public Response Page()
        {
            queryLogger.Record(new DbQueryRecord(
                "SELECT * FROM users WHERE id = @id",
                new Dictionary<string, object?> { ["@id"] = 42 },
                DurationMs: 1.85,
                IsError: false,
                ErrorMessage: null,
                ExecutedAt: DateTimeOffset.UtcNow));

            messengerCollector.RecordDispatched(new { OrderId = 99 }, "async", ["DelayStamp"]);

            return new Response("<html><body><h1>Hello Profiler</h1></body></html>", HttpStatusCodes.Ok, new Dictionary<string, object?>
            {
                [HttpHeaders.ContentType] = MediaTypes.TextHtmlUtf8
            });
        }
    }

    [Fact]
    public async Task WebProfiler_CollectsAll6Panels_InjectsToolbar_AndRendersHtmlInspector()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"orchestra_prof_{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(tempDir, "config"));

        try
        {
            var queryLogger = new InMemoryDbQueryLogger();
            var kernel = new OrchestraKernel()
                .SetProjectDirectory(tempDir)
                .AddBundle<Orchestra.Bundle.WebProfilerBundle.WebProfilerBundle>()
                .ConfigureServices(c =>
                {
                    c.RegisterInstance<IDbQueryLogger>(queryLogger);
                    c.RegisterInstance(queryLogger);
                    c.Register<ProfilerDemoController>();
                });

            var httpKernel = kernel.Boot(debug: true);

            // 1. Hit HTML endpoint -> collects Request, Security, DB, Event, Messenger, Exception + injects toolbar
            var pageRes = await httpKernel.HandleAsync(Request.Create("/profiler-demo/page"));
            Assert.Equal(HttpStatusCodes.Ok, pageRes.StatusCode);

            var token = pageRes.Headers.Get<string>("X-Debug-Token");
            Assert.False(string.IsNullOrWhiteSpace(token));
            Assert.Contains("id=\"orchestra-wdt\"", pageRes.Content);
            Assert.Contains("DB: <strong style=\"color:#38bdf8;\">1 query", pageRes.Content);

            var storage = kernel.Container.Get<ProfilerStorage>();
            var profile = storage.Find(token!);
            Assert.NotNull(profile);
            Assert.NotNull(profile.CollectorData);
            Assert.Equal(6, profile.CollectorData.Count);
            Assert.Equal(1, profile.CollectorData["db"]["query_count"]);
            Assert.Equal(1, profile.CollectorData["messenger"]["message_count"]);
            Assert.Equal(false, profile.CollectorData["exception"]["has_exception"]);

            // 2. Inspect /_profiler/{token}?panel=db -> renders HTML dashboard
            var detailReq = Request.Create(
                $"/_profiler/{token}",
                query: new Dictionary<string, object?> { ["panel"] = "db" },
                headers: new Dictionary<string, object?> { [HttpHeaders.Accept] = "text/html" });

            var detailRes = await httpKernel.HandleAsync(detailReq);
            Assert.Equal(HttpStatusCodes.Ok, detailRes.StatusCode);
            Assert.Contains("text/html", detailRes.Headers.Get<string>(HttpHeaders.ContentType));
            Assert.Contains("SELECT * FROM users WHERE id = @id", detailRes.Content);

            // 3. Inspect /_profiler?format=json -> returns JSON summary
            var jsonIndexReq = Request.Create(
                "/_profiler",
                query: new Dictionary<string, object?> { ["format"] = "json" });
            var jsonIndexRes = await httpKernel.HandleAsync(jsonIndexReq);
            Assert.Contains("application/json", jsonIndexRes.Headers.Get<string>(HttpHeaders.ContentType));
            Assert.Contains(token!, jsonIndexRes.Content);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }
}
